using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.Models.ClassModels;
using System.Text.Json;

namespace HRMS2.Controllers
{
    public class OnDutyController : BasePageController
    {
        public OnDutyController(PermissionHelper permissionHelper, HRMSDbContext context) : base(permissionHelper, context)
        {
        }

        //public async Task<IActionResult> Index()
        //{
        //    var pageId = await SetupPagePermissionsAsync("OnDuty");
        //    if (pageId == Guid.Empty)
        //        return NotFound("Page not found in database.");

        //    var currentEmp = await GetEmployeeForCurrentUserAsync();
        //    if (!currentEmp.IsAdminUser)
        //    {
        //        if (currentEmp.Employee == null)
        //            return RedirectToAction("AccessDenied", "Login");
        //    }

        //    if (ViewBag.HasNoAccess == true)
        //        return RedirectToAction("AccessDenied", "Login");


        //    IQueryable<OnDuty> listQuery = _context.OnDuties.AsQueryable();
        //    if (!currentEmp.IsAdminUser)
        //    {
        //        listQuery = listQuery.Where(i => i.EmployeeCode == currentEmp.Employee.EmployeeCode);
        //    }
        //    listQuery = listQuery.OrderByDescending(x => x.CreatedOn);

        //    var list = (bool)ViewBag.CanView
        //        ? await listQuery.ToListAsync()
        //        : new List<OnDuty>();

        //    return View(list);
        //}

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // ================= PERMISSION =================
            var pageId = await _context.Pages
                .Where(p => p.PageName == "OnDuty")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found in database.");

            ViewBag.CanAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);    // Add
            ViewBag.CanDelete = await _permissionHelper.HasPermissionAsync(pageId, 2); // Delete
            ViewBag.CanEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);   // Edit
            ViewBag.CanView = await _permissionHelper.HasPermissionAsync(pageId, 4);   // View

            if (!ViewBag.CanView)
                return RedirectToAction("AccessDenied", "Login");

            // ================= LOGGED USER =================
            string username = User.Identity?.Name ?? "";
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Username == username);
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);
            int loggedRoleId = user.RoleId;
            string roleName = role?.RoleName ?? "";

            // ================= STATUS FILTER =================
            string filterStatus = HttpContext.Request.Query["status"].ToString();
            if (string.IsNullOrWhiteSpace(filterStatus))
                filterStatus = "All";
            ViewBag.FilterStatus = filterStatus;

            // ================= FETCH DATA =================
            List<OnDuty> onDuties = new();

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                // Admin sees all
                onDuties = await _context.OnDuties
                    .Include(x => x.Employee)
                    .OrderByDescending(x => x.CreatedOn)
                    .ToListAsync();
            }
            else if (roleName == "HR")
            {
                var loc = await _context.LocationMasters
                    .FirstOrDefaultAsync(x => x.LocationId == user.Locationid);

                if (loc?.IsGlobal == true)
                {
                    onDuties = await _context.OnDuties
                        .Include(x => x.Employee)
                        .Where(od => _context.Employees.Any(e =>
                            e.Id == od.EmployeeId &&
                            e.EmploymentDetails.CompanyId == user.CompanyId))
                        .OrderByDescending(x => x.CreatedOn)
                        .ToListAsync();
                }
                else
                {
                    onDuties = await _context.OnDuties
                        .Include(x => x.Employee)
                        .Where(od => _context.Employees.Any(e =>
                            e.Id == od.EmployeeId &&
                            e.EmploymentDetails.LocationId == user.Locationid))
                        .OrderByDescending(x => x.CreatedOn)
                        .ToListAsync();
                }
            }
            else
            {
                // Employee & Supervisor
                onDuties = await _context.OnDuties
                    .Include(x => x.Employee)
                    .Where(od =>
                        od.Employee.EmployeeCode == username ||
                        _context.Employees.Any(e =>
                            e.EmploymentDetails.ReportingManager.EmployeeCode == username &&
                            e.Id == od.EmployeeId))
                    .OrderByDescending(x => x.CreatedOn)
                    .ToListAsync();
            }

            // ================= APPROVAL MATRIX =================
            foreach (var od in onDuties)
            {
                od.CanApprove = false;

                // ❌ cannot approve own request
                if (od.Employee.EmployeeCode == username)
                    continue;

                // Only Pending
                if (od.Status != "Pending")
                    continue;

                var emp = await _context.Employees.Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == od.EmployeeId);

                if (emp == null)
                    continue;

                var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId == 108 && // 🔥 OnDuty Approval Type
                    c.IsActive);

                if (config == null)
                    continue;

                var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);
                if (approvers == null)
                    continue;

                var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);
                if (myRole == null)
                    continue;

                var history = await _context.OnDutyApprovalHistory
                    .Where(h => h.OnDutyId == od.Id)
                    .ToListAsync();

                bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

                // Same level approval
                if (sameLevel)
                {
                    if (!history.Any())
                        od.CanApprove = true;

                    continue;
                }

                // Multi level approval
                var approvedLevels = history
                    .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
                    .Distinct()
                    .ToList();

                int lowestLevel = approvers.Min(a => a.Level);

                if (!approvedLevels.Any())
                {
                    if (myRole.Level == lowestLevel)
                        od.CanApprove = true;

                    continue;
                }

                int highestApproved = approvedLevels.Max();

                int nextLevel = approvers
                    .Where(a => a.Level > highestApproved)
                    .Select(a => a.Level)
                    .OrderBy(x => x)
                    .FirstOrDefault();

                if (myRole.Level == nextLevel)
                    od.CanApprove = true;
            }

            // ================= STATUS FILTER =================
            if (filterStatus != "All")
            {
                onDuties = onDuties.Where(x => x.Status == filterStatus).ToList();
            }

            return View(onDuties);
        }



        // GET: OnDuty/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            var pageId = await SetupPagePermissionsAsync("OnDuty");
            if (pageId == Guid.Empty)
                return NotFound("Page not found in database.");

            var currentEmp = await GetEmployeeForCurrentUserAsync();
            if (!currentEmp.IsAdminUser)
            {
                if (currentEmp.Employee == null)
                    return RedirectToAction("AccessDenied", "Login");
            }

            if (ViewBag.HasNoAccess == true)
                return RedirectToAction("AccessDenied", "Login");

            var onDutyModel = new OnDuty
            {
                EmployeeId = currentEmp.Employee?.Id ?? 0,
                Status = "Pending",
                FromDate = DateTime.Today,
                ToDate = DateTime.Today.AddDays(1)
            };

            if (id > 0)
            {
                onDutyModel = await _context.OnDuties
                                            .Where(i => i.Id == id)
                                            .FirstOrDefaultAsync();
            }

            ViewBag.IsAdminUser = currentEmp.IsAdminUser;
            ViewBag.CurrentEmployee = currentEmp.Employee;
            await BindDropdownsAsync(currentEmp);

            return View(onDutyModel);
        }

        // POST: OnDuty/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(OnDuty onDuty)
        {
            if (!ModelState.IsValid)
            {
                var currentEmp = await GetEmployeeForCurrentUserAsync();
                if (!currentEmp.IsAdminUser)
                {
                    if (currentEmp.Employee == null)
                        return RedirectToAction("AccessDenied", "Login");
                }

                ViewBag.IsAdminUser = currentEmp.IsAdminUser;
                ViewBag.CurrentEmployee = currentEmp.Employee;
                await BindDropdownsAsync(currentEmp);
                return View(onDuty);
            }


            if (onDuty.Id <= 0)
            {
                // CREATE
                onDuty.CreatedOn = DateTime.Now;
                _context.OnDuties.Add(onDuty);
            }
            else
            {
                // UPDATE
                _context.OnDuties.Update(onDuty);
            }
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "✅ OnDuty created successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _context.OnDuties.FindAsync(id);
            if (entity != null)
                _context.OnDuties.Remove(entity);

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "OnDuty entry deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        #region Page-specific helpers
        private async Task BindDropdownsAsync(CurrentEmployeeDetails currentEmpDetail)
        {
            var currentEmp = currentEmpDetail.Employee;
            // OD status lookup
            ViewBag.OdStatus = GetLookupOptionsByCode("LKP0018");

            var reportingEmployeesQuery = await GetReportingEmployeesToCurrentUserQueryAsync(currentEmpDetail.IsAdminUser);
            var reportingEmployeesData = new List<SelectListItem>();

            var userDetail = await GetCurrentUserDetailsAsync();
            if (userDetail != null && userDetail.RoleId != 6)
            {
                reportingEmployeesData = await reportingEmployeesQuery
                    .OrderBy(e => e.FirstName)
                    .Select(e => new SelectListItem
                    {
                        Value = e.Id.ToString(),
                        Text = e.EmployeeCode + " - " + e.GetFullName()
                    })
                    .ToListAsync();
            }

            if (currentEmp != null)
            {
                if (reportingEmployeesData.Count > 0)
                {
                    reportingEmployeesData.Insert(0, new SelectListItem
                    {
                        Value = currentEmp.Id.ToString(),
                        Text = currentEmp.EmployeeCode + " - " + currentEmp.GetFullName()
                    });
                }
            }

            ViewBag.ReportingEmployees = reportingEmployeesData;
        }

        #endregion

        [HttpPost]
        [Route("OnDuty/ApproveReject")]
        public async Task<IActionResult> ApproveReject([FromBody] OnDutyApprovalDto dto)
        {
            var onduty = await _context.OnDuties.FindAsync(dto.Id);
            if (onduty == null)
                return Json(new { success = false, message = "OnDuty request not found" });

            // Logged in user
            string loggedUsername = User.Identity?.Name ?? "";
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Username == loggedUsername);
            var role = await _context.Roles.FirstOrDefaultAsync(x => x.RoleID == user.RoleId);

            // Employee
            var emp = await _context.Employees.FirstOrDefaultAsync(x => x.Id == onduty.EmployeeId);
            if (emp == null)
                return Json(new { success = false, message = "Employee not found" });

            // Load Approval Matrix
            var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                c.CompanyId == emp.EmploymentDetails.CompanyId &&
                c.LocationId == emp.EmploymentDetails.LocationId &&
                c.ApprovalTypeId == 108 &&    // 🔥 OnDuty
                c.IsActive);

            if (config == null)
                return Json(new { success = false, message = "Approval configuration not found" });

            var approvers = System.Text.Json.JsonSerializer
                .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

            // ----------------------------
            // Rejection
            // ----------------------------
            if (dto.Status == "Rejected")
            {
                onduty.Status = "Rejected";
            }
            else
            {
                bool sameLevel = approvers.GroupBy(x => x.Level).Count() == 1;
                bool overrideRole = config.ApproverT1OverrideRoleId == user.RoleId;

                if (sameLevel || overrideRole)
                {
                    onduty.Status = "Approved";   // Final approval
                }
                else
                {
                    int maxLevel = approvers.Max(a => a.Level);

                    int approvedLevels = _context.OnDutyApprovalHistory
                        .Where(x => x.OnDutyId == onduty.Id && x.Action == "Approved")
                        .Select(x => approvers.First(a => a.RoleID == x.ApproverRoleId).Level)
                        .Distinct()
                        .Count();

                    onduty.Status = (approvedLevels + 1 == maxLevel) ? "Approved" : "Pending";
                }
            }

            // Update main table
            onduty.Remarks = dto.Remarks;
            onduty.ApprovedOn = DateTime.Now;

            // Save History
            _context.OnDutyApprovalHistory.Add(new OnDutyApprovalHistory
            {
                OnDutyId = onduty.Id,
                ApproverUsername = loggedUsername,
                ApproverRoleId = user.RoleId,
                ApproverRoleName = role?.RoleName,
                Action = dto.Status,
                Remarks = dto.Remarks,
                ActionDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "OnDuty request " + onduty.Status + " successfully"
            });
        }


    }
}
