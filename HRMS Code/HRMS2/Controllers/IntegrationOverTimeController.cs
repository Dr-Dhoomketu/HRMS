using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Models.ClassModels;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace HRMS2.Controllers
    {
        public class IntegrationOverTimeController : BasePageController
        {
            public IntegrationOverTimeController(PermissionHelper permissionHelper, HRMSDbContext context) : base(permissionHelper, context)
            {
            }



        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // ================= PERMISSION =================
            var pageId = await _context.Pages
                .Where(p => p.PageName == "OverTime")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found in database.");

            ViewBag.CanAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            ViewBag.CanDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            ViewBag.CanEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            ViewBag.CanView = await _permissionHelper.HasPermissionAsync(pageId, 4);

            if (!ViewBag.CanView)
                return RedirectToAction("AccessDenied", "Login");

            // ================= LOGGED USER =================
            string username = User.Identity?.Name ?? "";

            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.Username == username);

            if (user == null)
                return RedirectToAction("AccessDenied", "Login");

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            int loggedRoleId = user.RoleId;
            string roleName = role?.RoleName ?? "";

            // 🔥 Get logged employee properly
            var currentEmployee = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(e => e.EmployeeCode == username);

            if (currentEmployee == null && roleName != "Admin" && roleName != "Super Admin")
                return RedirectToAction("AccessDenied", "Login");

            // ================= STATUS FILTER =================
            string filterStatus = HttpContext.Request.Query["status"].ToString();
            if (string.IsNullOrWhiteSpace(filterStatus))
                filterStatus = "All";

            ViewBag.FilterStatus = filterStatus;

            // ================= FETCH DATA =================
            List<IntegrationOverTime> overtimes = new();

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                overtimes = await _context.IntegrationOverTime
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
                    overtimes = await _context.IntegrationOverTime
                        .Include(x => x.Employee)
                        .Where(ot => _context.Employees.Any(e =>
                            e.Id == ot.EmployeeId &&
                            e.EmploymentDetails.CompanyId == user.CompanyId))
                        .OrderByDescending(x => x.CreatedOn)
                        .ToListAsync();
                }
                else
                {
                    overtimes = await _context.IntegrationOverTime
                        .Include(x => x.Employee)
                        .Where(ot =>
                            ot.EmployeeId == currentEmployee.Id ||
                            _context.Employees.Any(e =>
                                e.Id == ot.EmployeeId &&
                                e.EmploymentDetails.ReportingManagerId == currentEmployee.Id))
                        .OrderByDescending(x => x.CreatedOn)
                        .ToListAsync();
                }
            }
            else
            {
                overtimes = await _context.IntegrationOverTime
                    .Include(x => x.Employee)
                        .ThenInclude(e => e.EmploymentDetails)
                    .Where(ot =>
                        ot.EmployeeId == currentEmployee.Id ||
                        _context.Employees.Any(e =>
                            e.Id == ot.EmployeeId &&
                            e.EmploymentDetails.ReportingManagerId == currentEmployee.Id))
                    .OrderByDescending(x => x.CreatedOn)
                    .ToListAsync();
            }

            // ================= APPROVAL MATRIX =================
            foreach (var ot in overtimes)
            {
                ot.CanApprove = false;

                // ❌ Cannot approve own request
                if (ot.EmployeeId == currentEmployee?.Id)
                    continue;

                if (ot.Status != "Pending")
                    continue;

                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == ot.EmployeeId);

                if (emp == null)
                    continue;

                var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId == 110 &&
                    c.IsActive);

                if (config == null)
                    continue;

                var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);
                if (approvers == null)
                    continue;

                var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);
                if (myRole == null)
                    continue;

                var history = await _context.OverTimeApprovalHistory
                    .Where(h => h.OverTimeId == ot.Id)
                    .ToListAsync();

                bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

                if (sameLevel)
                {
                    if (!history.Any())
                        ot.CanApprove = true;

                    continue;
                }

                var approvedLevels = history
                    .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
                    .Distinct()
                    .ToList();

                int lowestLevel = approvers.Min(a => a.Level);

                if (!approvedLevels.Any())
                {
                    if (myRole.Level == lowestLevel)
                        ot.CanApprove = true;

                    continue;
                }

                int highestApproved = approvedLevels.Max();

                int nextLevel = approvers
                    .Where(a => a.Level > highestApproved)
                    .Select(a => a.Level)
                    .OrderBy(x => x)
                    .FirstOrDefault();

                if (myRole.Level == nextLevel)
                    ot.CanApprove = true;
            }

            if (filterStatus != "All")
            {
                overtimes = overtimes
                    .Where(x => x.Status == filterStatus)
                    .ToList();
            }

            return View(overtimes);
        }



        // GET: OverTime/Upsert
        public async Task<IActionResult> Upsert(int? id)
            {
                var pageId = await SetupPagePermissionsAsync("OverTime");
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

                var OverTimeModel = new IntegrationOverTime
                {
                    EmployeeId = currentEmp.Employee?.Id ?? 0,
                    Status = "Pending",
                    FromDate = DateTime.Today,
                    ToDate = DateTime.Today.AddDays(1)
                };

                if (id > 0)
                {
                    OverTimeModel = await _context.IntegrationOverTime
                                                .Where(i => i.Id == id)
                                                .FirstOrDefaultAsync();
                }

                ViewBag.IsAdminUser = currentEmp.IsAdminUser;
                ViewBag.CurrentEmployee = currentEmp.Employee;
                await BindDropdownsAsync(currentEmp);

                return View(OverTimeModel);
            }

            // POST: OverTime/Upsert
            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Upsert(IntegrationOverTime OverTime)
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
                    return View(OverTime);
                }

                if (OverTime.Id <= 0)
                {
                    // CREATE
                    OverTime.CreatedOn = DateTime.Now;
                _context.IntegrationOverTime.Add(OverTime);
                }
                else
                {
                // UPDATE
                _context.IntegrationOverTime.Update(OverTime);
                }
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "✅ Over Time created successfully!";
                return RedirectToAction(nameof(Index));
            }


            [HttpPost]
            public async Task<IActionResult> Delete(int id)
            {
                var entity = await _context.IntegrationOverTime.FindAsync(id);
                if (entity != null)
                _context.IntegrationOverTime.Remove(entity);

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "OverTime entry deleted successfully.";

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
                            Value = e.EmployeeCode,
                            Text = e.EmployeeCode + " - " +
                                   e.FirstName + " " +
                                   (string.IsNullOrEmpty(e.MiddleName) ? "" : e.MiddleName + " ") +
                                   e.LastName
                        })
                        .ToListAsync();
                }

                if (currentEmp != null)
                {
                    if (reportingEmployeesData.Count > 0)
                    {
                        reportingEmployeesData.Insert(0, new SelectListItem
                        {
                            Value = currentEmp.EmployeeCode,
                            Text = currentEmp.EmployeeCode + " - " +
                                       currentEmp.FirstName + " " +
                                       (string.IsNullOrEmpty(currentEmp.MiddleName) ? "" : currentEmp.MiddleName + " ") +
                                       currentEmp.LastName
                        });
                    }
                }

                ViewBag.ReportingEmployees = reportingEmployeesData;
            }

            #endregion

            [HttpPost]
            [Route("OverTime/ApproveReject")]
            public async Task<IActionResult> ApproveReject([FromBody] OverTimeApprovalDto dto)
            {
                var overtime = await _context.IntegrationOverTime.FindAsync(dto.Id);
                if (overtime == null)
                    return Json(new { success = false, message = "OverTime request not found" });

                string loggedUsername = User.Identity?.Name ?? "";
                var user = await _context.Users.FirstOrDefaultAsync(x => x.Username == loggedUsername);
                var role = await _context.Roles.FirstOrDefaultAsync(x => x.RoleID == user.RoleId);

            var emp = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(x => x.Id == overtime.EmployeeId);
            if (emp == null)
                    return Json(new { success = false, message = "Employee not found" });
            var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                 c.CompanyId == emp.EmploymentDetails.CompanyId &&
                 c.LocationId == emp.EmploymentDetails.LocationId &&
                 c.ApprovalTypeId == 110 &&
                 c.IsActive
                   );
         

            if (config == null)
                    return Json(new { success = false, message = "Approval configuration not found" });

                var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (dto.Status == "Rejected")
                {
                    overtime.Status = "Rejected";
                }
                else
                {
                    bool sameLevel = approvers.GroupBy(x => x.Level).Count() == 1;
                    bool overrideRole = config.ApproverT1OverrideRoleId == user.RoleId;

                    if (sameLevel || overrideRole)
                    {
                        overtime.Status = "Approved";
                    }
                    else
                    {
                        int maxLevel = approvers.Max(a => a.Level);

                        int approvedLevels = _context.OverTimeApprovalHistory
                            .Where(x => x.OverTimeId == overtime.Id && x.Action == "Approved")
                            .Select(x => approvers.First(a => a.RoleID == x.ApproverRoleId).Level)
                            .Distinct()
                            .Count();

                        overtime.Status = (approvedLevels + 1 == maxLevel) ? "Approved" : "Pending";
                    }
                }

                overtime.Remarks = dto.Remarks;
                overtime.ApprovedOn = DateTime.Now;

                _context.OverTimeApprovalHistory.Add(new OverTimeApprovalHistory
                {
                    OverTimeId = overtime.Id,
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
                    message = "OverTime request " + overtime.Status + " successfully"
                });
            }

        }
    }



