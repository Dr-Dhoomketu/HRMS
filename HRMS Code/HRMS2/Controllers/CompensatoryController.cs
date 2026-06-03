using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Models.ClassModels;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Text.Json;

namespace HRMS2.Controllers
{
    public class CompensatoryController : BasePageController
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        private object list;

        public CompensatoryController(PermissionHelper permissionHelper, HRMSDbContext context) : base(permissionHelper, context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }



        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // ================= PERMISSION =================
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Compensatory")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found.");

            ViewBag.CanAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            ViewBag.CanDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            ViewBag.CanEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            ViewBag.CanView = await _permissionHelper.HasPermissionAsync(pageId, 4);

            if (!ViewBag.CanView)
                return RedirectToAction("AccessDenied", "Login");

            // ================= LOGGED USER =================
            string username = User.Identity?.Name ?? "";

            var user = await _context.Users.FirstOrDefaultAsync(x => x.Username == username);
            var role = await _context.Roles.FirstOrDefaultAsync(x => x.RoleID == user.RoleId);

            int loggedRoleId = user.RoleId;
            string roleName = role?.RoleName ?? "";

            // ================= STATUS FILTER =================
            string filterStatus = HttpContext.Request.Query["status"].ToString();
            if (string.IsNullOrWhiteSpace(filterStatus))
                filterStatus = "All";

            ViewBag.FilterStatus = filterStatus;

            // ================= FETCH DATA  =================
            List<Compensatory> compensatories = new();



            if (roleName == "Admin" || roleName == "Super Admin")
            {
                compensatories = await _context.Compensatory
                    .Include(x => x.Employee)
                    .ToListAsync();
            }
            else if (roleName == "HR")
            {
                var loc = await _context.LocationMasters
                    .FirstOrDefaultAsync(l => l.LocationId == user.Locationid);

                if (loc?.IsGlobal == true)
                {
                    compensatories = await _context.Compensatory
                        .Include(x => x.Employee)
                        .Where(c =>
                            _context.Employees.Any(e =>
                                e.Id == c.EmployeeId &&
                                e.EmploymentDetails.CompanyId == user.CompanyId))
                        .ToListAsync();
                }
                else
                {
                    compensatories = await _context.Compensatory
                        .Include(x => x.Employee)
                        .Where(c =>
                            _context.Employees.Any(e =>
                                e.Id == c.EmployeeId &&
                                e.EmploymentDetails.LocationId == user.Locationid))
                        .ToListAsync();
                }
            }
            else
            {
                compensatories = await _context.Compensatory
                    .Include(x => x.Employee)
                    .Where(c =>
                        c.Employee.EmployeeCode == username ||

                        _context.Employees.Any(e =>
                            e.Id == c.EmployeeId &&
                            (
                                e.EmploymentDetails.ReportingManager.EmployeeCode == username ||
                                e.EmploymentDetails.HOD.EmployeeCode == username
                            )
                        )
                    )
                    .ToListAsync();
            }


            // =====================================================
            // 🔥 APPROVAL MATRIX 
            // =====================================================
            foreach (var c in compensatories)
            {
                c.CanApprove = false;

                // ❌ cannot approve own request
                if (c.Employee.EmployeeCode == username)
                    continue;

                // ❌ only pending allowed
                if (c.Status != "Pending")
                    continue;
                // ✅ ADMIN OVERRIDE
                if (roleName == "Admin" || roleName == "Super Admin")
                {
                    c.CanApprove = true;
                    continue;
                }
                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == c.EmployeeId);

                if (emp == null)
                    continue;

                var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(x =>
                    x.CompanyId == emp.EmploymentDetails.CompanyId &&
                    x.LocationId == emp.EmploymentDetails.LocationId &&

                    x.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    x.ApprovalTypeId == 109 &&
                    x.IsActive
                );

                if (config == null)
                    continue;

                var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null)
                    continue;

                var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);

                // ✅ ONLY THIS CHECK
                if (myRole != null)
                {
                    c.CanApprove = true;
                }
            }

            // ================= STATUS FILTER =================
            if (filterStatus != "All")
                compensatories = compensatories
                    .Where(x => x.Status == filterStatus)
                    .ToList();

            return View(compensatories);
        }




        // GET: Compensatory/Upsert

        public async Task<IActionResult> Upsert(int? id)
        {
            var pageId = await SetupPagePermissionsAsync("Compensatory");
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

            var CompensatoryModel = new Compensatory
            {
                EmployeeId = currentEmp.Employee?.Id ?? 0,
                Status = "Pending",
                FromDate = DateTime.Today,
                ToDate = DateTime.Today.AddDays(1)
            };

            if (id > 0)
            {
                CompensatoryModel = await _context.Compensatory
                                            .Where(i => i.Id == id)
                                            .FirstOrDefaultAsync();
            }

            ViewBag.IsAdminUser = currentEmp.IsAdminUser;
            ViewBag.CurrentEmployee = currentEmp.Employee;

            var cof = GetLookupByCode("LKP0012")
            .FirstOrDefault(x => x.Text == "COF");
            ViewBag.LeaveTypes = new List<SelectListItem>
            {
                new SelectListItem
                {
                    Value = cof.Value,
                    Text = cof.Text,
                    Selected = true
                }
            };

            await BindDropdownsAsync(currentEmp);

            return View(CompensatoryModel);
        }

        // POST: Compensatory/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Compensatory Compensatory)
        {
            if (!ModelState.IsValid)
            {
                var currentEmp = await GetEmployeeForCurrentUserAsync();

                ViewBag.IsAdminUser = currentEmp.IsAdminUser;
                ViewBag.CurrentEmployee = currentEmp.Employee;

                await BindDropdownsAsync(currentEmp);

                return View(Compensatory);
            }

            // 🔥 Convert EmployeeCode → EmployeeId
            if (!string.IsNullOrEmpty(Compensatory.EmployeeCode))
            {
                var emp = await _context.Employees
                    .Where(e => e.EmployeeCode == Compensatory.EmployeeCode)
                    .Select(e => new { e.Id })
                    .FirstOrDefaultAsync();

                if (emp != null)
                {
                    Compensatory.EmployeeId = emp.Id;
                }
                else
                {
                    ModelState.AddModelError("", "Employee not found.");
                    return View(Compensatory);
                }
            }

            if (Compensatory.Id <= 0)
            {
                Compensatory.CreatedOn = DateTime.Now;
                _context.Compensatory.Add(Compensatory);
            }
            else
            {
                _context.Compensatory.Update(Compensatory);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "✅ COF created successfully!";
            return RedirectToAction(nameof(Index));
        }

       
        private List<SelectListItem> GetLookupByCode(string code)
        {
            var lookup = _context.Lookups.FirstOrDefault(l => l.LookupCode == code && l.Status);
            if (lookup == null) return new List<SelectListItem>();

            return _context.LookupDetails
                .Where(ld => ld.RefLookupId == lookup.id && ld.Status)
                .OrderBy(ld => ld.DetailName)
                .Select(ld => new SelectListItem
                {
                    Value = ld.Id.ToString(),
                    Text = ld.DetailName
                })
                .ToList();
        }
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _context.Compensatory.FindAsync(id);
            if (entity != null)
                _context.Compensatory.Remove(entity);

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "COF entry deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        #region Page-specific helpers

        private async Task BindDropdownsAsync(CurrentEmployeeDetails currentEmpDetail)
        {
            var currentEmp = currentEmpDetail.Employee;
            var reportingEmployeesData = new List<SelectListItem>();

            var userDetail = await GetCurrentUserDetailsAsync();

            var employeesQuery = _context.Employees
                .Include(e => e.EmploymentDetails)
                .AsNoTracking()
                .Where(e => e.Status == "Active")
                .AsQueryable();

            // ✅ Admin OR HR → ALL employees
            if (currentEmpDetail.IsAdminUser || userDetail?.RoleName == "HR")
            {
                reportingEmployeesData = await employeesQuery
                    .OrderBy(e => e.FirstName)
                    .Select(e => new SelectListItem
                    {
                        Value = e.EmployeeCode,
                        Text = e.EmployeeCode + " - " + e.GetFullName()
                    })
                    .ToListAsync();
            }
            else if (currentEmp != null)
            {
                // ✅ HOD / RM → only reporting employees
                employeesQuery = employeesQuery.Where(e =>
                    e.EmploymentDetails.ReportingManagerId == currentEmp.Id
                    || e.EmploymentDetails.HODId == currentEmp.Id
                );

                reportingEmployeesData = await employeesQuery
                    .OrderBy(e => e.FirstName)
                    .Select(e => new SelectListItem
                    {
                        Value = e.EmployeeCode,
                        Text = e.EmployeeCode + " - " + e.GetFullName()
                    })
                    .ToListAsync();
            }

            // ✅ Add current employee at top
            if (currentEmp != null)
            {
                reportingEmployeesData.Insert(0, new SelectListItem
                {
                    Value = currentEmp.EmployeeCode,
                    Text = currentEmp.EmployeeCode + " - " + currentEmp.GetFullName()
                });
            }

            ViewBag.ReportingEmployees = reportingEmployeesData;
        }

        [HttpPost]
        [Route("Compensatory/ApproveReject")]
        public async Task<IActionResult> ApproveReject([FromBody] CompensatoryApprovalDto dto)
        {
            // ===============================
            // 1️⃣ Get COF request
            // ===============================
            var comp = await _context.Compensatory
                .FirstOrDefaultAsync(x => x.Id == dto.Id);

            if (comp == null)
                return Json(new { success = false, message = "Compensatory request not found" });

            // ===============================
            // 2️⃣ Logged user
            // ===============================
            string loggedUsername = User.Identity?.Name ?? "";

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == loggedUsername);

            if (user == null)
                return Json(new { success = false, message = "User not found" });

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            // ===============================
            // 3️⃣ Employee details
            // ===============================
            var emp = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(e => e.Id == comp.EmployeeId);

            if (emp?.EmploymentDetails == null)
                return Json(new { success = false, message = "Employment details not found" });

            // ===============================
            // 4️⃣ Get Approval Configuration
            // ===============================
            var config = await _context.ApprovalConfigurations
                .Where(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId == 109 &&
                    c.IsActive)
                .OrderByDescending(c => c.ConfigId)
                .FirstOrDefaultAsync();

            if (config == null)
                return Json(new { success = false, message = "Approval configuration not found" });

            var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

            if (approvers == null || !approvers.Any())
                return Json(new { success = false, message = "Approval roles not configured" });

            // ===============================
            // 5️⃣ ROLE CHECK
            // ===============================
            var myRole = approvers.FirstOrDefault(a => a.RoleID == user.RoleId);

            if (myRole == null)
                return Json(new { success = false, message = "You are not authorized to approve" });

            // ===============================
            // 6️⃣ REJECT FLOW
            // ===============================
            if (dto.Status == "Rejected")
            {
                comp.Status = "Rejected";
            }
            else
            {
                // ===============================
                // 🔥 OVERRIDE ROLE → DIRECT APPROVAL
                // ===============================
                if (config.ApproverT1OverrideRoleId != null &&
                    config.ApproverT1OverrideRoleId == user.RoleId)
                {
                    comp.Status = "Approved";
                }
                else
                {
                    // ===============================
                    // 🔥 GROUP LEVELS
                    // ===============================
                    var levelGroups = approvers
                        .GroupBy(a => a.Level)
                        .OrderBy(g => g.Key)
                        .ToList();

                    int currentLevel = 0;

                    foreach (var level in levelGroups)
                    {
                        var levelRoles = level.Select(x => x.RoleID).ToList();

                        var approvedAtLevel = await _context.CompensatoryApprovalHistory
                            .Where(x => x.CompensatoryId == comp.Id &&
                                        x.Action == "Approved" &&
                                        levelRoles.Contains(x.ApproverRoleId ?? 0))
                            .Select(x => x.ApproverRoleId)
                            .Distinct()
                            .ToListAsync();

                        // 👉 Find first incomplete level
                        if (approvedAtLevel.Count < levelRoles.Count)
                        {
                            currentLevel = level.Key;
                            break;
                        }
                    }

                    // ===============================
                    // ❌ VALIDATION: ONLY CURRENT LEVEL CAN APPROVE
                    // ===============================
                    if (myRole.Level != currentLevel)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "You are not allowed to approve at this stage"
                        });
                    }

                    // ===============================
                    // ❌ PREVENT DUPLICATE APPROVAL
                    // ===============================
                    bool alreadyApproved = await _context.CompensatoryApprovalHistory
                        .AnyAsync(x =>
                            x.CompensatoryId == comp.Id &&
                            x.ApproverRoleId == user.RoleId &&
                            x.Action == "Approved");

                    if (alreadyApproved)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "You already approved this request"
                        });
                    }

                    // ===============================
                    // ✅ SAVE APPROVAL HISTORY
                    // ===============================
                    _context.CompensatoryApprovalHistory.Add(new CompensatoryApprovalHistory
                    {
                        CompensatoryId = comp.Id,
                        ApproverUsername = loggedUsername,
                        ApproverRoleId = user.RoleId,
                        ApproverRoleName = role?.RoleName,
                        Action = dto.Status,
                        Remarks = dto.Remarks,
                        ActionDate = DateTime.UtcNow
                    });

                    // ===============================
                    // 🔥 CHECK LEVEL COMPLETION
                    // ===============================
                    var currentLevelRoles = approvers
                        .Where(a => a.Level == currentLevel)
                        .Select(a => a.RoleID)
                        .ToList();

                    var approvedRolesAtLevel = await _context.CompensatoryApprovalHistory
                        .Where(x =>
                            x.CompensatoryId == comp.Id &&
                            x.Action == "Approved" &&
                            currentLevelRoles.Contains(x.ApproverRoleId ?? 0))
                        .Select(x => x.ApproverRoleId)
                        .Distinct()
                        .ToListAsync();

                    approvedRolesAtLevel.Add(user.RoleId);

                    bool levelCompleted = approvedRolesAtLevel
                        .Distinct()
                        .Count() == currentLevelRoles.Count;

                    // ===============================
                    // 🔥 FINAL APPROVAL CHECK
                    // ===============================
                    int maxLevel = approvers.Max(a => a.Level);

                    if (currentLevel == maxLevel && levelCompleted)
                    {
                        comp.Status = "Approved";   // ✅ FINAL
                    }
                    else
                    {
                        comp.Status = "Pending";    // ⏳ Continue flow
                    }
                }
            }

            // ===============================
            // 7️⃣ SAVE REMARKS
            // ===============================
            comp.Remarks = dto.Remarks;
            comp.ApprovedOn = DateTime.Now;

            // ===============================
            // 🔥 LEAVE CREDIT (FINAL APPROVAL ONLY)
            // ===============================
            bool isFinalApproved = comp.Status == "Approved" && dto.Status == "Approved";

            if (isFinalApproved)
            {
                int leaveTypeId = comp.LeaveTypeID;

                decimal credit = 0;

                if (comp.FullDay == 1)
                    credit = 1;
                else if (comp.HalfDay == 1)
                    credit = 0.5m;

                if (credit > 0)
                {
                    var leaveBalance = await _context.LeaveBalanceDetails
                        .FirstOrDefaultAsync(x =>
                            x.EmployeeId == comp.EmployeeId &&
                            x.LeaveDetailId == leaveTypeId);

                    if (leaveBalance != null)
                    {
                        leaveBalance.LeaveCount += credit;
                        leaveBalance.LastCreditDate = DateTime.Now;
                    }
                    else
                    {
                        _context.LeaveBalanceDetails.Add(new LeaveBalanceDetail
                        {
                            EmployeeId = comp.EmployeeId,
                            EmpName = emp.GetFullName(),
                            LeaveDetailId = leaveTypeId,
                            LeaveCount = credit,
                            LastCreditDate = DateTime.Now
                        });
                    }
                }
            }

            // ===============================
            // 🔟 SAVE CHANGES
            // ===============================
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Compensatory request " + comp.Status + " successfully"
            });
        }




        #endregion
    }
}






//using HRMS2.Data;
//using HRMS2.Models;
//using HRMS2.Models.ClassModels;
//using HRMS2.ViewComponents;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;
//using System.Text.Json;

//namespace HRMS2.Controllers
//{
//    public class CompensatoryController : BasePageController
//    {
//        private readonly PermissionHelper _permissionHelper;
//        private readonly HRMSDbContext _context;
//        private object list;

//        public CompensatoryController(PermissionHelper permissionHelper, HRMSDbContext context) : base(permissionHelper, context)
//        {
//            _permissionHelper = permissionHelper;
//            _context = context;
//        }

//        //public async Task<IActionResult> Index()
//        //{
//        //	var pageId = await SetupPagePermissionsAsync("Compensatory");
//        //	if (pageId == Guid.Empty)
//        //		return NotFound("Page not found in database.");

//        //	var currentEmp = await GetEmployeeForCurrentUserAsync();
//        //	if (!currentEmp.IsAdminUser)
//        //	{
//        //		if (currentEmp.Employee == null)
//        //			return RedirectToAction("AccessDenied", "Login");
//        //	}

//        //	if (ViewBag.HasNoAccess == true)
//        //		return RedirectToAction("AccessDenied", "Login");


//        //          IQueryable<Compensatory> listQuery = _context.Compensatory.AsQueryable();
//        //          if (!currentEmp.IsAdminUser)
//        //          {
//        //              listQuery = listQuery.Where(i => i.EmployeeCode == currentEmp.Employee.EmployeeCode);
//        //          }
//        //	listQuery = listQuery.OrderByDescending(x => x.CreatedOn);

//        //          var list = (bool)ViewBag.CanView
//        //              ? await listQuery.ToListAsync()
//        //              : new List<Compensatory>();

//        //          return View(list);
//        //      }


//        [HttpGet]
//        public async Task<IActionResult> Index()
//        {
//            // ================= PERMISSION =================
//            var pageId = await _context.Pages
//                .Where(p => p.PageName == "Compensatory")
//                .Select(p => p.PageID)
//                .FirstOrDefaultAsync();

//            if (pageId == Guid.Empty)
//                return NotFound("Page not found.");

//            ViewBag.CanAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
//            ViewBag.CanDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
//            ViewBag.CanEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
//            ViewBag.CanView = await _permissionHelper.HasPermissionAsync(pageId, 4);

//            if (!ViewBag.CanView)
//                return RedirectToAction("AccessDenied", "Login");

//            // ================= LOGGED USER =================
//            string username = User.Identity?.Name ?? "";

//            var user = await _context.Users.FirstOrDefaultAsync(x => x.Username == username);
//            var role = await _context.Roles.FirstOrDefaultAsync(x => x.RoleID == user.RoleId);

//            int loggedRoleId = user.RoleId;
//            string roleName = role?.RoleName ?? "";

//            // ================= STATUS FILTER =================
//            string filterStatus = HttpContext.Request.Query["status"].ToString();
//            if (string.IsNullOrWhiteSpace(filterStatus))
//                filterStatus = "All";

//            ViewBag.FilterStatus = filterStatus;

//            // ================= FETCH DATA  =================
//            List<Compensatory> compensatories = new();

//            if (roleName == "Admin" || roleName == "Super Admin")
//            {
//                compensatories = await _context.Compensatory
//                    .Include(x => x.Employee)
//                    .ToListAsync();
//            }
//            else if (roleName == "HR")
//            {
//                var loc = await _context.LocationMasters
//                    .FirstOrDefaultAsync(x => x.LocationId == user.Locationid);

//                if (loc?.IsGlobal == true)
//                {
//                    compensatories = await _context.Compensatory
//                        .Include(x => x.Employee)
//                        .Where(c => _context.Employees.Any(e =>
//                            e.Id == c.EmployeeId &&
//                            e.EmploymentDetails.CompanyId == user.CompanyId))
//                        .ToListAsync();
//                }
//                else
//                {
//                    compensatories = await _context.Compensatory
//                        .Include(x => x.Employee)
//                        .Where(c => _context.Employees.Any(e =>
//                            e.Id == c.EmployeeId &&
//                            e.EmploymentDetails.LocationId == user.Locationid))
//                        .ToListAsync();
//                }
//            }
//            else
//            {
//                compensatories = await _context.Compensatory
//                    .Include(x => x.Employee)
//                    .Where(c =>
//                        c.Employee.EmployeeCode == username ||
//                        _context.Employees.Any(e =>
//                            e.EmploymentDetails.ReportingManager.EmployeeCode == username &&
//                            e.Id == c.EmployeeId))
//                    .ToListAsync();
//            }

//            // =====================================================
//            // 🔥 APPROVAL MATRIX 
//            // =====================================================
//            foreach (var c in compensatories)
//            {
//                c.CanApprove = false;

//                // ❌ cannot approve own
//                if (c.Employee.EmployeeCode == username)
//                    continue;

//                // Only Pending
//                if (c.Status != "Pending")
//                    continue;

//                var emp = await _context.Employees.Include(e => e.EmploymentDetails)
//                    .FirstOrDefaultAsync(e => e.Id == c.EmployeeId);

//                if (emp == null)
//                    continue;

//                var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(x =>
//                    x.CompanyId == emp.EmploymentDetails.CompanyId &&
//                    x.LocationId == emp.EmploymentDetails.LocationId &&
//                    x.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
//                    x.ApprovalTypeId == 109 &&     // 🔥 Compensatory
//                    x.IsActive
//                );

//                if (config == null)
//                    continue;

//                var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);
//                if (approvers == null)
//                    continue;

//                var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);
//                if (myRole == null)
//                    continue;

//                var history = await _context.CompensatoryApprovalHistory
//                    .Where(h => h.CompensatoryId == c.Id)
//                    .ToListAsync();

//                bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

//                // Same level approval
//                if (sameLevel)
//                {
//                    if (!history.Any())
//                        c.CanApprove = true;

//                    continue;
//                }

//                // Multi level approval
//                var approvedLevels = history
//                    .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
//                    .Distinct()
//                    .ToList();

//                int lowestLevel = approvers.Min(a => a.Level);

//                if (!approvedLevels.Any())
//                {
//                    if (myRole.Level == lowestLevel)
//                        c.CanApprove = true;

//                    continue;
//                }

//                int highestApproved = approvedLevels.Max();

//                int nextLevel = approvers
//                    .Where(a => a.Level > highestApproved)
//                    .Select(a => a.Level)
//                    .OrderBy(x => x)
//                    .FirstOrDefault();

//                if (myRole.Level == nextLevel)
//                    c.CanApprove = true;
//            }

//            // ================= STATUS FILTER =================
//            if (filterStatus != "All")
//                compensatories = compensatories
//                    .Where(x => x.Status == filterStatus)
//                    .ToList();

//            return View(compensatories);
//        }




//        // GET: Compensatory/Upsert
//        public async Task<IActionResult> Upsert(int? id)
//        {
//            var pageId = await SetupPagePermissionsAsync("Compensatory");
//            if (pageId == Guid.Empty)
//                return NotFound("Page not found in database.");

//            var currentEmp = await GetEmployeeForCurrentUserAsync();
//            if (!currentEmp.IsAdminUser)
//            {
//                if (currentEmp.Employee == null)
//                    return RedirectToAction("AccessDenied", "Login");
//            }

//            if (ViewBag.HasNoAccess == true)
//                return RedirectToAction("AccessDenied", "Login");

//            var CompensatoryModel = new Compensatory
//            {
//                EmployeeId = currentEmp.Employee?.Id ?? 0,
//                Status = "Pending",
//                FromDate = DateTime.Today,
//                ToDate = DateTime.Today.AddDays(1)
//            };

//            if (id > 0)
//            {
//                CompensatoryModel = await _context.Compensatory
//                                            .Where(i => i.Id == id)
//                                            .FirstOrDefaultAsync();
//            }

//            ViewBag.IsAdminUser = currentEmp.IsAdminUser;
//            ViewBag.CurrentEmployee = currentEmp.Employee;

//            var cof = GetLookupByCode("LKP0012")
//            .FirstOrDefault(x => x.Text == "COF");
//            ViewBag.LeaveTypes = new List<SelectListItem>
//            {
//                new SelectListItem
//                {
//                    Value = cof.Value,
//                    Text = cof.Text,
//                    Selected = true
//                }
//            };

//            await BindDropdownsAsync(currentEmp);

//            return View(CompensatoryModel);
//        }

//        // POST: Compensatory/Upsert
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Upsert(Compensatory Compensatory)
//        {
//            if (!ModelState.IsValid)
//            {
//                var currentEmp = await GetEmployeeForCurrentUserAsync();
//                if (!currentEmp.IsAdminUser)
//                {
//                    if (currentEmp.Employee == null)
//                        return RedirectToAction("AccessDenied", "Login");
//                }

//                ViewBag.IsAdminUser = currentEmp.IsAdminUser;
//                ViewBag.CurrentEmployee = currentEmp.Employee;
//                await BindDropdownsAsync(currentEmp);
//                return View(Compensatory);
//            }

//            if (Compensatory.Id <= 0)
//            {
//                // CREATE
//                Compensatory.CreatedOn = DateTime.Now;
//                _context.Compensatory.Add(Compensatory);
//            }
//            else
//            {
//                // UPDATE
//                _context.Compensatory.Update(Compensatory);
//            }
//            await _context.SaveChangesAsync();

//            TempData["SuccessMessage"] = "✅ COF created successfully!";
//            return RedirectToAction(nameof(Index));
//        }

//        private List<SelectListItem> GetLookupByCode(string code)
//        {
//            var lookup = _context.Lookups.FirstOrDefault(l => l.LookupCode == code && l.Status);
//            if (lookup == null) return new List<SelectListItem>();

//            return _context.LookupDetails
//                .Where(ld => ld.RefLookupId == lookup.id && ld.Status)
//                .OrderBy(ld => ld.DetailName)
//                .Select(ld => new SelectListItem
//                {
//                    Value = ld.Id.ToString(),
//                    Text = ld.DetailName
//                })
//                .ToList();
//        }
//        [HttpPost]
//        public async Task<IActionResult> Delete(int id)
//        {
//            var entity = await _context.Compensatory.FindAsync(id);
//            if (entity != null)
//                _context.Compensatory.Remove(entity);

//            await _context.SaveChangesAsync();
//            TempData["SuccessMessage"] = "COF entry deleted successfully.";

//            return RedirectToAction(nameof(Index));
//        }

//        #region Page-specific helpers
//        private async Task BindDropdownsAsync(CurrentEmployeeDetails currentEmpDetail)
//        {
//            var currentEmp = currentEmpDetail.Employee;
//            // OD status lookup
//            ViewBag.OdStatus = GetLookupOptionsByCode("LKP0018");

//            var reportingEmployeesQuery = await GetReportingEmployeesToCurrentUserQueryAsync(currentEmpDetail.IsAdminUser);
//            var reportingEmployeesData = new List<SelectListItem>();

//            var userDetail = await GetCurrentUserDetailsAsync();
//            if (userDetail != null && userDetail.RoleId != 6)
//            {
//                reportingEmployeesData = await reportingEmployeesQuery
//                    .OrderBy(e => e.FirstName)
//                    .Select(e => new SelectListItem
//                    {
//                        Value = e.Id.ToString(),
//                        Text = e.EmployeeCode + " - " + e.GetFullName()
//                    })
//                    .ToListAsync();
//            }

//            if (currentEmp != null)
//            {
//                if (reportingEmployeesData.Count > 0)
//                {
//                    reportingEmployeesData.Insert(0, new SelectListItem
//                    {
//                        Value = currentEmp.Id.ToString(),
//                        Text = currentEmp.EmployeeCode + " - " + currentEmp.GetFullName()
//                    });
//                }
//            }

//            ViewBag.ReportingEmployees = reportingEmployeesData;
//        }

//        //[HttpPost]
//        //[Route("Compensatory/ApproveReject")]
//        //public async Task<IActionResult> ApproveReject([FromBody] CompensatoryApprovalDto dto)
//        //{
//        //    // 1️⃣ Fetch the compensatory request
//        //    var comp = await _context.Compensatory.FindAsync(dto.Id);
//        //    if (comp == null)
//        //        return Json(new { success = false, message = "Compensatory request not found" });

//        //    // 2️⃣ Logged in user
//        //    string loggedUsername = User.Identity?.Name ?? "";
//        //    var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loggedUsername);
//        //    var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

//        //    // 3️⃣ Get employee info
//        //    var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeCode == comp.EmployeeCode);

//        //    if (emp == null)
//        //        return Json(new { success = false, message = "Employee not found" });

//        //    // 4️⃣ Load Approval Matrix for Compensatory
//        //    var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
//        //        c.CompanyId == emp.Ref_CompanyId &&
//        //        c.LocationId == emp.Ref_LocationId &&
//        //        c.ApprovalTypeId == 81 && 
//        //        c.IsActive);

//        //    if (config == null)
//        //        return Json(new { success = false, message = "Approval configuration not found" });

//        //    var approvers = System.Text.Json.JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

//        //    // ---------------------------
//        //    // 5️⃣ Rejection
//        //    // ---------------------------
//        //    if (dto.Status == "Rejected")
//        //    {
//        //        comp.Status = "Rejected";
//        //    }
//        //    else
//        //    {
//        //        // 6️⃣ Check if single-level approval or override role
//        //        bool sameLevel = approvers.GroupBy(x => x.Level).Count() == 1;
//        //        bool overrideRole = config.ApproverT1OverrideRoleId == user.RoleId;

//        //        if (sameLevel || overrideRole)
//        //        {
//        //            comp.Status = "Approved";   // Final approval
//        //        }
//        //        else
//        //        {
//        //            // 7️⃣ Multi-level approval
//        //            int maxLevel = approvers.Max(a => a.Level);

//        //            int approvedLevels = _context.CompensatoryApprovalHistory
//        //                .Where(x => x.CompensatoryId == comp.Id && x.Action == "Approved")
//        //                .Select(x => approvers.First(a => a.RoleID == x.ApproverRoleId).Level)
//        //                .Distinct()
//        //                .Count();

//        //            comp.Status = (approvedLevels + 1 == maxLevel) ? "Approved" : "Pending";
//        //        }
//        //    }

//        //    // 8️⃣ Save remarks & date
//        //    comp.Remarks = dto.Remarks;
//        //    comp.ApprovedOn = DateTime.Now;

//        //    // 9️⃣ Save approval history
//        //    _context.CompensatoryApprovalHistory.Add(new Models.CompensatoryApprovalHistory
//        //    {
//        //        CompensatoryId = comp.Id,
//        //        ApproverUsername = loggedUsername,
//        //        ApproverRoleId = user.RoleId,
//        //        ApproverRoleName = role?.RoleName,
//        //        Action = dto.Status,
//        //        Remarks = dto.Remarks,
//        //        ActionDate = DateTime.UtcNow
//        //    });

//        //    // 🔥 Save changes
//        //    await _context.SaveChangesAsync();

//        //    return Json(new
//        //    {
//        //        success = true,
//        //        message = "Compensatory request " + comp.Status + " successfully"
//        //    });
//        //}

//        [HttpPost]
//        [Route("Compensatory/ApproveReject")]
//        public async Task<IActionResult> ApproveReject([FromBody] CompensatoryApprovalDto dto)
//        {
//            // 1️⃣ Fetch Compensatory request
//            var comp = await _context.Compensatory.FindAsync(dto.Id);
//            if (comp == null)
//                return Json(new { success = false, message = "Compensatory request not found" });

//            // 2️⃣ Logged in user
//            string loggedUsername = User.Identity?.Name ?? "";
//            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loggedUsername);
//            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

//            // 3️⃣ Employee
//            var emp = await _context.Employees.FirstOrDefaultAsync(e => e.Id == comp.EmployeeId);
//            if (emp == null)
//                return Json(new { success = false, message = "Employee not found" });

//            // 4️⃣ Approval Matrix (81 = Compensatory)
//            var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
//                c.CompanyId == emp.EmploymentDetails.CompanyId &&
//                c.LocationId == emp.EmploymentDetails.LocationId &&
//                c.ApprovalTypeId == 109 &&
//                c.IsActive);

//            if (config == null)
//                return Json(new { success = false, message = "Approval configuration not found" });

//            var approvers = System.Text.Json.JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

//            // ===============================
//            // 5️⃣ REJECT
//            // ===============================
//            if (dto.Status == "Rejected")
//            {
//                comp.Status = "Rejected";
//            }
//            else
//            {
//                bool sameLevel = approvers.GroupBy(x => x.Level).Count() == 1;
//                bool overrideRole = config.ApproverT1OverrideRoleId == user.RoleId;

//                if (sameLevel || overrideRole)
//                {
//                    comp.Status = "Approved";   // Final approval
//                }
//                else
//                {
//                    int maxLevel = approvers.Max(a => a.Level);

//                    int approvedLevels = _context.CompensatoryApprovalHistory
//                        .Where(x => x.CompensatoryId == comp.Id && x.Action == "Approved")
//                        .Select(x => approvers.First(a => a.RoleID == x.ApproverRoleId).Level)
//                        .Distinct()
//                        .Count();

//                    comp.Status = (approvedLevels + 1 == maxLevel) ? "Approved" : "Pending";
//                }
//            }

//            // 6️⃣ Save remarks & approved date
//            comp.Remarks = dto.Remarks;
//            comp.ApprovedOn = DateTime.Now;

//            // 7️⃣ Save Approval History
//            _context.CompensatoryApprovalHistory.Add(new CompensatoryApprovalHistory
//            {
//                CompensatoryId = comp.Id,
//                ApproverUsername = loggedUsername,
//                ApproverRoleId = user.RoleId,
//                ApproverRoleName = role?.RoleName,
//                Action = dto.Status,
//                Remarks = dto.Remarks,
//                ActionDate = DateTime.UtcNow
//            });

//            // ===============================
//            // 🔥 8️⃣ LEAVE CREDIT (Final Approval only)
//            // ===============================

//            bool isFinalApproved = comp.Status == "Approved" && dto.Status == "Approved";

//            if (isFinalApproved)
//            {
//                // LeaveDetailId of Compensatory Off
//                int compOffLeaveDetailId = comp.LeaveTypeID;

//                decimal credit = 0;
//                if (comp.FullDay == 1)
//                    credit = 1m;
//                else if (comp.HalfDay == 1)
//                    credit = 0.5m;

//                if (credit > 0)
//                {
//                    var leaveBalance = await _context.LeaveBalanceDetails.FirstOrDefaultAsync(x =>
//                        x.EmployeeId == comp.Employee.Id &&
//                        x.LeaveDetailId == compOffLeaveDetailId);

//                    if (leaveBalance != null)
//                    {
//                        // Add credit
//                        leaveBalance.LeaveCount += credit;
//                        leaveBalance.LastCreditDate = DateTime.Now;
//                    }
//                    else
//                    {
//                        // First entry
//                        _context.LeaveBalanceDetails.Add(new LeaveBalanceDetail
//                        {
//                            EmployeeId = comp.Employee.Id,
//                            EmpName = emp.GetFullName(),
//                            LeaveDetailId = compOffLeaveDetailId,
//                            LeaveCount = credit,
//                            LastCreditDate = DateTime.Now
//                        });
//                    }
//                }
//            }

//            // 🔥 9️⃣ Save everything
//            await _context.SaveChangesAsync();

//            return Json(new
//            {
//                success = true,
//                message = "Compensatory request " + comp.Status + " successfully"
//            });
//        }



//        #endregion
//    }
//}

