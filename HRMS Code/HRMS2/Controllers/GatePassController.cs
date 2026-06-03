using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.Models.ClassModels;
using HRMS2.Services;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class GatePassController : BasePageController
    {
        private readonly UserAccessHelper _userAccess;
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        private readonly IGraceService _graceService;
        public GatePassController(PermissionHelper permissionHelper, HRMSDbContext context, UserAccessHelper userAccess, IGraceService graceService) : base(permissionHelper, context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
            _userAccess = userAccess;
            _graceService = graceService;
        }

        //[HttpGet]
        //public async Task<IActionResult> Index()
        //{
        //    // ================= PERMISSION =================
        //    var pageId = await _context.Pages
        //        .Where(p => p.PageName == "Gate Pass")
        //        .Select(p => p.PageID)
        //        .FirstOrDefaultAsync();

        //    if (pageId == Guid.Empty)
        //        return NotFound("Page not found.");

        //    ViewBag.CanAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
        //    ViewBag.CanDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
        //    ViewBag.CanEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
        //    ViewBag.CanView = await _permissionHelper.HasPermissionAsync(pageId, 4);

        //    if (!ViewBag.CanView)
        //        return RedirectToAction("AccessDenied", "Login");

        //    // ================= LOGGED USER =================
        //    string username = User.Identity?.Name ?? "";
        //    var user = await _context.Users.FirstOrDefaultAsync(x => x.Username == username);
        //    var role = await _context.Roles.FirstOrDefaultAsync(x => x.RoleID == user.RoleId);

        //    int loggedRoleId = user.RoleId;
        //    string roleName = role?.RoleName ?? "";

        //    // ================= STATUS FILTER =================
        //    string filterStatus = HttpContext.Request.Query["status"].ToString();
        //    if (string.IsNullOrWhiteSpace(filterStatus))
        //        filterStatus = "All";

        //    ViewBag.FilterStatus = filterStatus;

        //    // ================= FETCH DATA =================
        //    List<GatePass> gatePasses = new();

        //    if (roleName == "Admin")
        //    {
        //        gatePasses = await _context.GatePass
        //            .Include(x => x.Employee)
        //            .ToListAsync();
        //    }
        //    else if (roleName == "HR")
        //    {
        //        var loc = await _context.LocationMasters.FirstOrDefaultAsync(x => x.LocationId == user.Locationid);

        //        if (loc?.IsGlobal == true)
        //        {
        //            gatePasses = await _context.GatePass
        //                .Include(x => x.Employee)
        //                .Where(x => x.Employee.EmploymentDetails.CompanyId == user.CompanyId)
        //                .ToListAsync();
        //        }
        //        else
        //        {
        //            gatePasses = await _context.GatePass
        //                .Include(x => x.Employee)
        //                .Where(x => x.Employee.EmploymentDetails.LocationId == user.Locationid)
        //                .ToListAsync();
        //        }
        //    }
        //    else
        //    {
        //        gatePasses = await _context.GatePass
        //            .Include(x => x.Employee)
        //            .Where(g => g.Employee.EmployeeCode == username ||
        //                _context.Employees.Any(e =>
        //                    e.EmploymentDetails.ReportingManager.OldEmployeeCode == username &&
        //                    e.EmployeeCode == g.Employee.EmployeeCode))
        //            .ToListAsync();
        //    }

        //    // =====================================================
        //    // 🔥 APPROVAL MATRIX TO GATE PASS
        //    // =====================================================
        //    foreach (var gp in gatePasses)
        //    {
        //        gp.CanApprove = false;

        //        // 1️⃣ Cannot approve own gate pass
        //        if (gp.Employee.EmployeeCode == username)
        //            continue;

        //        // 2️⃣ Only Pending
        //        if (gp.Status != "Pending")
        //            continue;

        //        // 3️⃣ Employee
        //        var emp = await _context.Employees.Include(e => e.EmploymentDetails)
        //            .FirstOrDefaultAsync(e => e.EmployeeCode == gp.Employee.EmployeeCode);

        //        if (emp == null)
        //            continue;

        //        // 4️⃣ Approval config 
        //        var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
        //            c.CompanyId == emp.EmploymentDetails.CompanyId &&
        //            c.LocationId == emp.EmploymentDetails.LocationId &&
        //            c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
        //            //c.ApprovalTypeId == 80 &&   // local
        //            c.ApprovalTypeId == 107 &&   // server
        //            c.IsActive
        //        );

        //        if (config == null)
        //            continue;

        //        var approvers = System.Text.Json.JsonSerializer
        //            .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

        //        if (approvers == null)
        //            continue;

        //        var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);
        //        if (myRole == null)
        //            continue;

        //        // 5️⃣ History
        //        var history = await _context.GatePassApprovalHistory
        //            .Where(h => h.GatePassId == gp.Id)
        //            .ToListAsync();

        //        bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

        //        // 6️⃣ Same-level approval
        //        if (sameLevel)
        //        {
        //            if (!history.Any())
        //                gp.CanApprove = true;

        //            continue;
        //        }

        //        // 7️⃣ Multi-level approval (Leave style)
        //        var approvedLevels = history
        //            .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
        //            .Distinct()
        //            .ToList();

        //        int lowestLevel = approvers.Min(a => a.Level);

        //        if (!approvedLevels.Any())
        //        {
        //            if (myRole.Level == lowestLevel)
        //                gp.CanApprove = true;

        //            continue;
        //        }

        //        int highestApproved = approvedLevels.Max();

        //        int nextLevel = approvers
        //            .Where(a => a.Level > highestApproved)
        //            .Select(a => a.Level)
        //            .OrderBy(x => x)
        //            .FirstOrDefault();

        //        if (myRole.Level == nextLevel)
        //            gp.CanApprove = true;
        //    }

        //    // ================= STATUS FILTER =================
        //    if (filterStatus != "All")
        //        gatePasses = gatePasses.Where(x => x.Status == filterStatus).ToList();

        //    return View(gatePasses);
        //}

        [HttpGet]
        public async Task<IActionResult> Index(string status = "All")
        {
            // ================= PERMISSION =================
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Gate Pass")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found.");

            ViewBag.CanAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            ViewBag.CanEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            ViewBag.CanDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            ViewBag.CanView = await _permissionHelper.HasPermissionAsync(pageId, 4);

            if (!(bool)ViewBag.CanView)
                return RedirectToAction("AccessDenied", "Login");

            // ================= LOGGED USER =================
            string username = User.Identity?.Name ?? "";

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username);

            if (user == null)
                return RedirectToAction("AccessDenied", "Login");

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            int loggedRoleId = user.RoleId;
            string roleName = role?.RoleName ?? "";

            ViewBag.FilterStatus = status;

            // ================= FETCH DATA =================
            IQueryable<GatePass> query = _context.GatePass
                .Include(g => g.Employee)
                .ThenInclude(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.ReportingManager);

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                // Full access
            }
            else if (roleName == "HR")
            {
                var loc = await _context.LocationMasters
                    .FirstOrDefaultAsync(l => l.LocationId == user.Locationid);

                if (loc?.IsGlobal == true)
                {
                    query = query.Where(g =>
                        g.Employee.EmploymentDetails.CompanyId == user.CompanyId);
                }
                else
                {
                    query = query.Where(g =>
                        g.Employee.EmploymentDetails.LocationId == user.Locationid);
                }
            }
            else
            {
                query = query.Where(g =>
                    g.Employee.EmployeeCode == username ||
                    g.Employee.EmploymentDetails.ReportingManager.EmployeeCode == username);
            }

            var gatePasses = await query.ToListAsync();

            // ================= LOAD HISTORY IN ONE SHOT =================
            var gatePassIds = gatePasses.Select(g => g.Id).ToList();

            var allHistories = await _context.GatePassApprovalHistory
                .Where(h => gatePassIds.Contains(h.GatePassId))
                .ToListAsync();

            // ================= LOAD ALL APPROVAL CONFIGS ONCE =================
            var configs = await _context.ApprovalConfigurations
                .Where(c => c.ApprovalTypeId == 107 && c.IsActive)
                .ToListAsync();

            // ==========================================================
            // 🔥 APPROVAL MATRIX LOGIC
            // ==========================================================
            foreach (var gp in gatePasses)
            {
                gp.CanApprove = false;

                if (gp.Status != "Pending")
                    continue;

                if (gp.Employee.EmployeeCode == username)
                    continue;

                var emp = gp.Employee;
                if (emp?.EmploymentDetails == null)
                    continue;

                var config = configs.FirstOrDefault(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId);

                if (config == null)
                    continue;

                var approvers = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null || !approvers.Any())
                    continue;

                var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);
                if (myRole == null)
                    continue;

                var history = allHistories
                    .Where(h => h.GatePassId == gp.Id)
                    .ToList();

                bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

                // ================= SAME LEVEL =================
                if (sameLevel)
                {
                    if (!history.Any())
                        gp.CanApprove = true;

                    continue;
                }

                // ================= MULTI LEVEL =================
                var approvedLevels = history
                    .Join(approvers,
                          h => h.ApproverRoleId,
                          a => a.RoleID,
                          (h, a) => a.Level)
                    .Distinct()
                    .ToList();

                int lowestLevel = approvers.Min(a => a.Level);

                if (!approvedLevels.Any())
                {
                    if (myRole.Level == lowestLevel)
                        gp.CanApprove = true;

                    continue;
                }

                int highestApproved = approvedLevels.Max();

                var nextLevel = approvers
                    .Where(a => a.Level > highestApproved)
                    .Select(a => a.Level)
                    .OrderBy(x => x)
                    .FirstOrDefault();

                if (myRole.Level == nextLevel)
                    gp.CanApprove = true;
            }

            // ================= STATUS FILTER =================
            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                gatePasses = gatePasses
                    .Where(g => g.Status == status)
                    .ToList();
            }

            return View(gatePasses);
        }

        //public async Task<IActionResult> Create()
        //{
        //    // 🔹 Generate GatePass No
        //    var lastCode = _context.GatePass
        //        .OrderByDescending(x => x.Id)
        //        .Select(x => x.GatePassNo)
        //        .FirstOrDefault();

        //    string newCode = "GP000001";
        //    if (!string.IsNullOrEmpty(lastCode))
        //    {
        //        int num = int.Parse(lastCode.Substring(2));
        //        newCode = "GP" + (num + 1).ToString("D6");
        //    }
        //    ViewBag.NewGatePassNo = newCode;

        //    var model = new GatePass
        //    {
        //        GatePassDate = DateTime.Today,
        //        FromDate = DateTime.Today,
        //        ToDate = DateTime.Today.AddDays(1)
        //    };

        //    var currentEmpDetail = await GetEmployeeForCurrentUserAsync();

        //    //if (!currentEmpDetail.IsAdminUser && currentEmpDetail.Employee == null)
        //    //    return RedirectToAction("AccessDenied", "Login");

        //    ViewBag.IsAdmin = currentEmpDetail.IsAdminUser;

        //    var emp = currentEmpDetail.Employee;

        //    // 🔹 Non Admin → Auto fill
        //    if (!currentEmpDetail.IsAdminUser && emp != null)
        //    {
        //        model.Ref_CompanyId = emp.EmploymentDetails.CompanyId;
        //        model.Ref_LocationId = emp.EmploymentDetails.LocationId;
        //        model.Ref_DepartmentId = emp.EmploymentDetails.DepartmentId ?? 0;
        //        model.EmployeeId = emp.Id;

        //        ViewBag.CurrentEmployee = emp;
        //    }

        //    // 🔹 Reporting Employees
        //    await BindGatePassEmployeeDropdown(currentEmpDetail);

        //    // 🔹 Bind Company / Location / Department
        //    await BindGatePassDropdowns(model, currentEmpDetail.IsAdminUser);

        //    return View(model);
        //}

        public async Task<IActionResult> Create()
        {
            var pageId = await SetupPagePermissionsAsync("Gate Pass");
            if (pageId == Guid.Empty)
                return NotFound("Page not found in database.");

            var currentEmp = await GetEmployeeForCurrentUserAsync();

            // 🔹 Generate GatePass No
            var lastCode = await _context.GatePass
                .OrderByDescending(x => x.Id)
                .Select(x => x.GatePassNo)
                .FirstOrDefaultAsync();

            string newCode = "GP000001";

            if (!string.IsNullOrEmpty(lastCode))
            {
                int num = int.Parse(lastCode.Substring(2));
                newCode = "GP" + (num + 1).ToString("D6");
            }

            var model = new GatePass
            {
                GatePassNo = newCode,
                GatePassDate = DateTime.Today,
                //GatePassDate = DateOnly.FromDateTime(DateTime.Now),
                FromDate = DateTime.Today,
                ToDate = DateTime.Today.AddDays(1)
            };

            ViewBag.NewGatePassNo = newCode;
            ViewBag.IsAdminUser = currentEmp.IsAdminUser;
            ViewBag.CurrentEmployee = currentEmp.Employee;

            string loggedUser = User.Identity?.Name ?? "";

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == loggedUser);

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            string roleName = role?.RoleName ?? "";

            Employee emp = null;

            if (roleName != "Admin" && roleName != "Super Admin")
            {
                emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.ReportingManager)
                    .FirstOrDefaultAsync(e => e.EmployeeCode == loggedUser);

                if (emp == null)
                {
                    TempData["Error"] = "Employee mapping not found.";
                    return RedirectToAction("Index");
                }
            }

            string loggedEmpCode = emp?.EmployeeCode ?? "";
            int? loggedLocationId = emp?.EmploymentDetails?.LocationId;

            List<Employee> employeesList = new();

            // ================= ROLE BASED FILTER =================

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employeesList = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e => e.Status == "Active")
                    .ToListAsync();
            }
            else if (roleName == "HR")
            {
                var loc = await _context.LocationMasters
                    .FirstOrDefaultAsync(l => l.LocationId == loggedLocationId);

                if (loc != null && loc.IsGlobal)
                {
                    var globalLocIds = await _context.LocationMasters
                        .Where(l => l.IsGlobal)
                        .Select(l => l.LocationId)
                        .ToListAsync();

                    employeesList = await _context.Employees
                        .Include(e => e.EmploymentDetails)
                        .Where(e =>
                            globalLocIds.Contains(e.EmploymentDetails.LocationId) &&
                            e.Status == "Active")
                        .ToListAsync();
                }
                else
                {
                    employeesList = await _context.Employees
                        .Include(e => e.EmploymentDetails)
                        .Where(e =>
                            e.EmploymentDetails.LocationId == loggedLocationId &&
                            e.Status == "Active")
                        .ToListAsync();
                }
            }
            else if (roleName == "Supervisor")
            {
                employeesList = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.ReportingManager)
                    .Where(e =>
                        e.Status == "Active" &&
                        (e.EmployeeCode == loggedEmpCode ||
                         e.EmploymentDetails.ReportingManager.EmployeeCode == loggedEmpCode))
                    .ToListAsync();
            }
            else
            {
                // Normal Employee
                employeesList = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e =>
                        e.EmployeeCode == loggedEmpCode &&
                        e.Status == "Active")
                    .ToListAsync();
            }

            // 🔹 Bind Dropdown Properly
            ViewBag.ReportingEmployees = employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = $"{e.EmployeeCode} - {e.FirstName} {e.LastName}"
                })
                .ToList();

            // 🔹 Auto fill for non admin
            if (!currentEmp.IsAdminUser && emp != null)
            {
                model.EmployeeId = emp.Id;
                model.Ref_CompanyId = emp.EmploymentDetails.CompanyId;
                model.Ref_LocationId = emp.EmploymentDetails.LocationId;
                model.Ref_DepartmentId = emp.EmploymentDetails.DepartmentId ?? 0;
            }

            await BindGatePassDropdowns(model, currentEmp.IsAdminUser);

            return View(model);
        }


        private async Task BindGatePassEmployeeDropdown(CurrentEmployeeDetails currentEmpDetail)
        {
            var currentEmp = currentEmpDetail.Employee;

            var reportingEmployeesQuery =
                await GetReportingEmployeesToCurrentUserQueryAsync(currentEmpDetail.IsAdminUser);

            var reportingEmployees = new List<SelectListItem>();

            var userDetail = await GetCurrentUserDetailsAsync();
            if (userDetail != null && userDetail.RoleId != 6)
            {
                reportingEmployees = await reportingEmployeesQuery
                    .OrderBy(e => e.FirstName)
                    .Select(e => new SelectListItem
                    {
                        Value = e.Id.ToString(),
                        Text = e.EmployeeCode + " - " + e.GetFullName()
                    })
                    .ToListAsync();
            }

            if (currentEmp != null && reportingEmployees.Any())
            {
                reportingEmployees.Insert(0, new SelectListItem
                {
                    Value = currentEmp.Id.ToString(),
                    Text = currentEmp.EmployeeCode + " - " + currentEmp.GetFullName()
                });
            }

            ViewBag.ReportingEmployees = reportingEmployees;
        }


        private async Task BindGatePassDropdowns(GatePass model, bool isAdmin)
        {
            if (isAdmin)
            {
                // Admin → All companies
                var companies = await _context.CompanyMasters
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName,
                        Selected = (model.Ref_CompanyId != 0 && c.CompanyId == model.Ref_CompanyId)
                    }).ToListAsync();

                ViewBag.Companies = companies;

                // 🔹 pick first company if Ref_CompanyId = 0
                int companyId = model.Ref_CompanyId != 0
                    ? model.Ref_CompanyId
                    : (companies.Count > 0 ? int.Parse(companies[0].Value) : 0);

                var locations = await _context.LocationMasters
                    .Where(l => l.Ref_CompanyId == companyId)
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName,
                        Selected = (model.Ref_LocationId != 0 && l.LocationId == model.Ref_LocationId)
                    }).ToListAsync();

                ViewBag.Locations = locations;

                int locationId = model.Ref_LocationId != 0
                    ? model.Ref_LocationId
                    : (locations.Count > 0 ? int.Parse(locations[0].Value) : 0);

                var departments = await _context.DepartmentMasters
                    .Where(d => d.Ref_LocationId == locationId)
                    .Select(d => new SelectListItem
                    {
                        Value = d.DepartmentId.ToString(),
                        Text = d.DepartmentName,
                        Selected = (model.Ref_DepartmentId != 0 && d.DepartmentId == model.Ref_DepartmentId)
                    }).ToListAsync();

                ViewBag.Departments = departments;
            }
            else
            {
                // Non-admin → Only own data
                ViewBag.Companies = await _context.CompanyMasters
                    .Where(c => c.CompanyId == model.Ref_CompanyId)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName,
                        Selected = true
                    }).ToListAsync();

                ViewBag.Locations = await _context.LocationMasters
                    .Where(l => l.LocationId == model.Ref_LocationId)
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName,
                        Selected = true
                    }).ToListAsync();

                ViewBag.Departments = await _context.DepartmentMasters
                    .Where(d => d.DepartmentId == model.Ref_DepartmentId)
                    .Select(d => new SelectListItem
                    {
                        Value = d.DepartmentId.ToString(),
                        Text = d.DepartmentName,
                        Selected = true
                    }).ToListAsync();
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GatePass model)
        {
            var currentEmpDetail = await GetEmployeeForCurrentUserAsync();

            if (!currentEmpDetail.IsAdminUser && currentEmpDetail.Employee == null)
                return RedirectToAction("AccessDenied", "Login");

            var currentEmployee = currentEmpDetail.Employee;
            int currentEmpId = currentEmployee?.Id ?? 0;

            // 🔐 SECURITY VALIDATION

            List<int> allowedEmployeeIds = new();

            if (currentEmpDetail.IsAdminUser)
            {
                allowedEmployeeIds = await _context.Employees
                    .Where(e => e.Status == "Active")
                    .Select(e => e.Id)
                    .ToListAsync();
            }
            else
            {
                var reportingIds = await _context.Employees
                    .Where(e =>
                        e.Status == "Active" &&
                        e.EmploymentDetails.ReportingManagerId == currentEmpId)
                    .Select(e => e.Id)
                    .ToListAsync();

                allowedEmployeeIds.Add(currentEmpId);
                allowedEmployeeIds.AddRange(reportingIds);
            }

            if (!allowedEmployeeIds.Contains(model.EmployeeId))
                return RedirectToAction("AccessDenied", "Login");

            model.FromDate = DateTime.Today.Add(model.FromDate.TimeOfDay);
            model.ToDate = DateTime.Today.Add(model.ToDate.TimeOfDay);
            // 🔹 Date Validation
            if (model.ToDate <= model.FromDate)
            {
                ModelState.AddModelError(nameof(GatePass.ToDate),
                    "To Time must be greater than From Time");
            }

            if (!ModelState.IsValid)
            {
                await RebindDropdowns(model, currentEmpDetail);
                return View(model);
            }

            // 🔹 IMPORTANT PART – FETCH FK DATA FROM DB

            var selectedEmployee = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(e => e.Id == model.EmployeeId);

            if (selectedEmployee == null)
            {
                ModelState.AddModelError("", "Invalid employee selected.");
                await RebindDropdowns(model, currentEmpDetail);
                return View(model);
            }

            // ✅ Always derive FK from employee
            model.Ref_CompanyId = selectedEmployee.EmploymentDetails.CompanyId;
            model.Ref_LocationId = selectedEmployee.EmploymentDetails.LocationId;
            model.Ref_DepartmentId = selectedEmployee.EmploymentDetails.DepartmentId ?? 0;

            // 🔹 Other Required Fields
            model.TotalMinutes = (int)(model.ToDate - model.FromDate).TotalMinutes;
            model.Status = "Pending";
            model.RequestDateTime = DateTime.Now;
            model.CreatedOn = DateTime.Now;

            _context.GatePass.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Gate Pass created successfully!";
            return RedirectToAction(nameof(Index));
        }

        private async Task RebindDropdowns(GatePass model, dynamic currentEmpDetail)
        {
            var employees = await _context.Employees
                .Where(e => e.Status == "Active")
                .ToListAsync();

            ViewBag.ReportingEmployees = employees
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = $"{e.EmployeeCode} - {e.FirstName} {e.LastName}"
                })
                .ToList();

            ViewBag.CurrentEmployee = currentEmpDetail.Employee;
            ViewBag.IsAdminUser = currentEmpDetail.IsAdminUser;
            ViewBag.NewGatePassNo = model.GatePassNo;
        }

        public async Task<IActionResult> Edit(int id)
        {
            var pageId = await SetupPagePermissionsAsync("Gate Pass");
            if (pageId == Guid.Empty)
                return NotFound("Page not found in database.");

            var gatePass = await _context.GatePass
                .FirstOrDefaultAsync(x => x.Id == id);

            if (gatePass == null)
                return NotFound();

            var currentEmp = await GetEmployeeForCurrentUserAsync();

            if (!currentEmp.IsAdminUser && currentEmp.Employee == null)
                return RedirectToAction("AccessDenied", "Login");

            ViewBag.IsAdminUser = currentEmp.IsAdminUser;
            ViewBag.CurrentEmployee = currentEmp.Employee;
            ViewBag.NewGatePassNo = gatePass.GatePassNo;

            string loggedUser = User.Identity?.Name ?? "";

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == loggedUser);

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            string roleName = role?.RoleName ?? "";

            Employee emp = null;

            if (roleName != "Admin" && roleName != "Super Admin")
            {
                emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.ReportingManager)
                    .FirstOrDefaultAsync(e => e.EmployeeCode == loggedUser);

                if (emp == null)
                {
                    TempData["Error"] = "Employee mapping not found.";
                    return RedirectToAction("Index");
                }
            }

            string loggedEmpCode = emp?.EmployeeCode ?? "";
            int? loggedLocationId = emp?.EmploymentDetails?.LocationId;

            List<Employee> employeesList = new();

            // ================= ROLE BASED FILTER =================

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employeesList = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e => e.Status == "Active")
                    .ToListAsync();
            }
            else if (roleName == "HR")
            {
                var loc = await _context.LocationMasters
                    .FirstOrDefaultAsync(l => l.LocationId == loggedLocationId);

                if (loc != null && loc.IsGlobal)
                {
                    var globalLocIds = await _context.LocationMasters
                        .Where(l => l.IsGlobal)
                        .Select(l => l.LocationId)
                        .ToListAsync();

                    employeesList = await _context.Employees
                        .Include(e => e.EmploymentDetails)
                        .Where(e =>
                            globalLocIds.Contains(e.EmploymentDetails.LocationId) &&
                            e.Status == "Active")
                        .ToListAsync();
                }
                else
                {
                    employeesList = await _context.Employees
                        .Include(e => e.EmploymentDetails)
                        .Where(e =>
                            e.EmploymentDetails.LocationId == loggedLocationId &&
                            e.Status == "Active")
                        .ToListAsync();
                }
            }
            else if (roleName == "Supervisor")
            {
                employeesList = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.ReportingManager)
                    .Where(e =>
                        e.Status == "Active" &&
                        (e.EmployeeCode == loggedEmpCode ||
                         e.EmploymentDetails.ReportingManager.EmployeeCode == loggedEmpCode))
                    .ToListAsync();
            }
            else
            {
                employeesList = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e =>
                        e.EmployeeCode == loggedEmpCode &&
                        e.Status == "Active")
                    .ToListAsync();
            }

            // 🔐 SECURITY CHECK
            if (!currentEmp.IsAdminUser &&
                !employeesList.Any(e => e.Id == gatePass.EmployeeId))
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            // 🔹 Bind Employee Dropdown
            ViewBag.ReportingEmployees = employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = $"{e.EmployeeCode} - {e.FirstName} {e.LastName}"
                })
                .ToList();

            // 🔹 Ensure FK values are correct (very important)
            var selectedEmployee = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(e => e.Id == gatePass.EmployeeId);

            if (selectedEmployee != null)
            {
                gatePass.Ref_CompanyId = selectedEmployee.EmploymentDetails.CompanyId;
                gatePass.Ref_LocationId = selectedEmployee.EmploymentDetails.LocationId;
                gatePass.Ref_DepartmentId = selectedEmployee.EmploymentDetails.DepartmentId ?? 0;
            }

            gatePass.FromDate = DateTime.Today.Add(gatePass.FromDate.TimeOfDay);
            gatePass.ToDate = DateTime.Today.Add(gatePass.ToDate.TimeOfDay);

            await BindGatePassDropdowns(gatePass, currentEmp.IsAdminUser);

            return View(gatePass);
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Edit(GatePass model)
        //{
        //    if (model.Id <= 0)
        //    {
        //        ModelState.AddModelError("", "Invalid Gate Pass record");
        //        return View("Create", model);
        //    }

        //    var currentEmpDetail = await GetEmployeeForCurrentUserAsync();

        //    if (!currentEmpDetail.IsAdminUser && currentEmpDetail.Employee == null)
        //        return RedirectToAction("AccessDenied", "Login");

        //    ViewBag.CurrentEmployee = currentEmpDetail.Employee;
        //    ViewBag.IsAdmin = currentEmpDetail.IsAdminUser;

        //    await BindGatePassEmployeeDropdown(currentEmpDetail);
        //    await BindGatePassDropdowns(model, currentEmpDetail.IsAdminUser);

        //    if (model.ToDate <= model.FromDate)
        //    {
        //        ModelState.AddModelError(nameof(GatePass.ToDate),
        //            "To Date & Time must be greater than From Date & Time");
        //    }

        //    if (!ModelState.IsValid)
        //    {
        //        ViewBag.NewGatePassNo = model.GatePassNo;
        //        return View("Create", model);
        //    }

        //    var dbGatePass = await _context.GatePass
        //        .FirstOrDefaultAsync(x => x.Id == model.Id);

        //    if (dbGatePass == null)
        //        return NotFound();

        //    if (!currentEmpDetail.IsAdminUser)
        //    {
        //        int currentEmpCode = currentEmpDetail.Employee.Id;

        //        var reportingEmployees = (ViewBag.ReportingEmployees as List<SelectListItem>)
        //                                    ?.Select(x => x.Value)
        //                                    .ToList() ?? new List<string>();

        //        bool isSelf = dbGatePass.EmployeeId == currentEmpCode;
        //        bool isReportingEmployee = reportingEmployees.Contains(dbGatePass.EmployeeId.ToString());

        //        if (!isSelf && !isReportingEmployee)
        //        {
        //            return RedirectToAction("AccessDenied", "Login");
        //        }
        //    }

        //    dbGatePass.FromDate = model.FromDate;
        //    dbGatePass.ToDate = model.ToDate;
        //    dbGatePass.TotalMinutes =
        //        (int)(model.ToDate - model.FromDate).TotalMinutes;

        //    dbGatePass.Purpose = model.Purpose;
        //    dbGatePass.GatePassType = model.GatePassType;
        //    dbGatePass.Remarks = model.Remarks;
        //    dbGatePass.ModifiedDate = DateTime.Now;

        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Gate Pass updated successfully!";
        //    return RedirectToAction(nameof(Index));
        //}

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(GatePass model)
        {
            if (model.Id <= 0)
                return NotFound();

            var currentEmpDetail = await GetEmployeeForCurrentUserAsync();

            if (!currentEmpDetail.IsAdminUser && currentEmpDetail.Employee == null)
                return RedirectToAction("AccessDenied", "Login");

            var currentEmployee = currentEmpDetail.Employee;
            int currentEmpId = currentEmployee?.Id ?? 0;

            // 🔹 Get Existing Record
            var dbGatePass = await _context.GatePass
                .FirstOrDefaultAsync(x => x.Id == model.Id);

            if (dbGatePass == null)
                return NotFound();

            // 🔐 SECURITY VALIDATION (DB BASED)

            List<int> allowedEmployeeIds = new();

            if (currentEmpDetail.IsAdminUser)
            {
                allowedEmployeeIds = await _context.Employees
                    .Where(e => e.Status == "Active")
                    .Select(e => e.Id)
                    .ToListAsync();
            }
            else
            {
                var reportingIds = await _context.Employees
                    .Where(e =>
                        e.Status == "Active" &&
                        e.EmploymentDetails.ReportingManagerId == currentEmpId)
                    .Select(e => e.Id)
                    .ToListAsync();

                allowedEmployeeIds.Add(currentEmpId);
                allowedEmployeeIds.AddRange(reportingIds);
            }

            if (!allowedEmployeeIds.Contains(dbGatePass.EmployeeId))
                return RedirectToAction("AccessDenied", "Login");

            // 🔹 Optional: Allow edit only if Pending
            if (dbGatePass.Status != "Pending")
            {
                TempData["Error"] = "Only pending gate passes can be edited.";
                return RedirectToAction(nameof(Index));
            }

            // 🔹 Date Validation
            if (model.ToDate <= model.FromDate)
            {
                ModelState.AddModelError(nameof(GatePass.ToDate),
                    "To Time must be greater than From Time");
            }

            if (!ModelState.IsValid)
            {
                await RebindDropdowns(model, currentEmpDetail);
                ViewBag.NewGatePassNo = model.GatePassNo;
                return View(model);
            }

            // 🔹 If Employee changed → re-fetch FK safely
            if (dbGatePass.EmployeeId != model.EmployeeId)
            {
                var selectedEmployee = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == model.EmployeeId);

                if (selectedEmployee == null)
                {
                    ModelState.AddModelError("", "Invalid employee selected.");
                    await RebindDropdowns(model, currentEmpDetail);
                    return View(model);
                }

                dbGatePass.EmployeeId = selectedEmployee.Id;
                dbGatePass.Ref_CompanyId = selectedEmployee.EmploymentDetails.CompanyId;
                dbGatePass.Ref_LocationId = selectedEmployee.EmploymentDetails.LocationId;
                dbGatePass.Ref_DepartmentId =
                    selectedEmployee.EmploymentDetails.DepartmentId ?? 0;
            }

            // 🔹 Update Editable Fields
            dbGatePass.FromDate = model.FromDate;
            dbGatePass.ToDate = model.ToDate;
            dbGatePass.TotalMinutes =
                (int)(model.ToDate - model.FromDate).TotalMinutes;

            dbGatePass.Purpose = model.Purpose;
            dbGatePass.GatePassType = model.GatePassType;
            dbGatePass.Remarks = model.Remarks;
            dbGatePass.ModifiedDate = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Gate Pass updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var gatePass = await _context.GatePass
                .FirstOrDefaultAsync(x => x.Id == id);

            if (gatePass == null)
            {
                return NotFound();
            }

            _context.GatePass.Remove(gatePass);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Gate Pass deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        public JsonResult GetLocations(int companyId)
        {
            return Json(_context.LocationMasters.Where(x => x.Ref_CompanyId == companyId)
                .Select(x => new { x.LocationId, x.LocationName }));
        }

        public JsonResult GetDepartments(int locationId)
        {
            return Json(_context.DepartmentMasters.Where(x => x.Ref_LocationId == locationId)
                .Select(x => new { x.DepartmentId, x.DepartmentName }));
        }

        public JsonResult GetEmployees(int departmentId)
        {
            return Json(_context.Employees.Where(x => x.EmploymentDetails.DepartmentId == departmentId)
                .Select(x => new { x.Id, EmployeeName = x.GetFullName() }));
        }

        //[HttpPost]
        //[Route("GatePass/ApproveReject")]
        //public async Task<IActionResult> ApproveReject([FromBody] GatePassApprovalDto dto)
        //{
        //    var gp = await _context.GatePass.FindAsync(dto.Id);
        //    if (gp == null)
        //        return Json(new { success = false, message = "Gate pass not found" });

        //    string loggedUsername = User.Identity?.Name ?? "";
        //    var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loggedUsername);
        //    var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

        //    var emp = await _context.Employees.FirstOrDefaultAsync(e => e.Id == gp.EmployeeId);

        //    // 🔥 Approval Matrix Load
        //    var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
        //        c.CompanyId == emp.EmploymentDetails.CompanyId &&
        //        c.LocationId == emp.EmploymentDetails.LocationId &&
        //        //c.ApprovalTypeId == 80 &&   // local
        //        c.ApprovalTypeId == 107 &&   // server
        //        c.IsActive);

        //    var approvers = System.Text.Json.JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

        //    // ---------------------------
        //    // Rejection
        //    // ---------------------------
        //    if (dto.Status == "Rejected")
        //    {
        //        gp.Status = "Rejected";
        //    }
        //    else
        //    {
        //        bool sameLevel = approvers.GroupBy(x => x.Level).Count() == 1;
        //        bool overrideRole = config.ApproverT1OverrideRoleId == user.RoleId;

        //        if (sameLevel || overrideRole)
        //        {
        //            gp.Status = "Approved";   // 🔥 Final approval
        //        }
        //        else
        //        {
        //            int maxLevel = approvers.Max(a => a.Level);

        //            int approvedLevels = _context.GatePassApprovalHistory
        //                .Where(x => x.GatePassId == gp.Id && x.Action == "Approved")
        //                .Select(x => approvers.First(a => a.RoleID == x.ApproverRoleId).Level)
        //                .Distinct()
        //                .Count();

        //            gp.Status = (approvedLevels + 1 == maxLevel) ? "Approved" : "Pending";
        //        }
        //    }

        //    gp.Remarks = dto.Remarks;
        //    gp.ApprovalDate = DateTime.Now;

        //    // 🔥 Save History
        //    _context.GatePassApprovalHistory.Add(new Models.GatePassApprovalHistory
        //    {
        //        GatePassId = gp.Id,
        //        ApproverUsername = loggedUsername,
        //        ApproverRoleId = user.RoleId,
        //        ApproverRoleName = role?.RoleName,
        //        Action = dto.Status,
        //        Remarks = dto.Remarks,
        //        ActionDate = DateTime.UtcNow
        //    });

        //    await _context.SaveChangesAsync();

        //    return Json(new
        //    {
        //        success = true,
        //        message = "Gate Pass " + gp.Status + " successfully"
        //    });
        //}

        [HttpPost]
        [Route("GatePass/ApproveReject")]
        public async Task<IActionResult> ApproveReject([FromBody] GatePassApprovalDto dto)
        {
            if (dto == null)
                return Json(new { success = false, message = "Invalid request" });

            var gp = await _context.GatePass
                .Include(g => g.Employee)
                .ThenInclude(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(g => g.Id == dto.Id);

            if (gp == null)
                return Json(new { success = false, message = "Gate pass not found" });

            if (gp.Status != "Pending")
                return Json(new { success = false, message = "Already processed" });

            string loggedUsername = User.Identity?.Name ?? "";

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == loggedUsername);

            if (user == null)
                return Json(new { success = false, message = "User not found" });

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            var emp = gp.Employee;

            if (emp?.EmploymentDetails == null)
                return Json(new { success = false, message = "Employee details missing" });

            // ================= LOAD APPROVAL CONFIG =================
            var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                c.CompanyId == emp.EmploymentDetails.CompanyId &&
                c.LocationId == emp.EmploymentDetails.LocationId &&
                c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                c.ApprovalTypeId == 107 &&
                c.IsActive);

            if (config == null)
                return Json(new { success = false, message = "Approval configuration missing" });

            var approvers = System.Text.Json.JsonSerializer
                .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

            if (approvers == null || !approvers.Any())
                return Json(new { success = false, message = "Approver matrix invalid" });

            var myRole = approvers.FirstOrDefault(a => a.RoleID == user.RoleId);

            if (myRole == null && config.ApproverT1OverrideRoleId != user.RoleId)
                return Json(new { success = false, message = "You are not authorized to approve" });

            // ================= PREVENT DUPLICATE APPROVAL =================
            bool alreadyApproved = await _context.GatePassApprovalHistory
                .AnyAsync(h => h.GatePassId == gp.Id &&
                               h.ApproverRoleId == user.RoleId);

            if (alreadyApproved)
                return Json(new { success = false, message = "You already approved this request" });

            // ================= REJECTION =================
            if (dto.Status == "Rejected")
            {
                gp.Status = "Rejected";
            }
            else
            {
                bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;
                bool overrideRole = config.ApproverT1OverrideRoleId == user.RoleId;

                if (sameLevel || overrideRole)
                {
                    gp.Status = "Approved";   // final approval
                }
                else
                {
                    var history = await _context.GatePassApprovalHistory
                        .Where(h => h.GatePassId == gp.Id)
                        .ToListAsync();

                    var approvedLevels = history
                        .Join(approvers,
                              h => h.ApproverRoleId,
                              a => a.RoleID,
                              (h, a) => a.Level)
                        .Distinct()
                        .ToList();

                    int maxLevel = approvers.Max(a => a.Level);
                    int myLevel = myRole.Level;

                    // check if this is final level
                    if (myLevel == maxLevel)
                    {
                        gp.Status = "Approved";
                    }
                    else
                    {
                        gp.Status = "Pending";
                    }
                }
            }

            gp.Remarks = dto.Remarks;
            gp.ApprovalDate = DateTime.UtcNow;

            // ================= SAVE HISTORY =================
            _context.GatePassApprovalHistory.Add(new GatePassApprovalHistory
            {
                GatePassId = gp.Id,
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
                message = "Gate Pass " + gp.Status + " successfully"
            });
        }


        #region Security
        public async Task<IActionResult> Security()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> GetData()
        {
            var data = await _context.GatePass.Where(x => DateOnly.FromDateTime((DateTime)x.GatePassDate) == DateOnly.FromDateTime(DateTime.Now)).Where(x => x.GatePassType == "Personal").Where(x => x.Status == "Approved" || x.Status == "Started").Include(x => x.Employee).Include(x => x.Department)
                .Select(x => new
                {
                    x.Id,
                    x.GatePassNo,
                    EmployeeCode = x.Employee.EmployeeCode ?? "",
                    EmployeeName = x.Employee.GetFullName() ?? "",
                    x.Department.DepartmentName,
                    startTime = x.FromDate,
                    endTime = x.ToDate,
                    x.Status
                }).ToListAsync();

            return Json(new { data });
        }

        // START
        [HttpPost]
        public async Task<IActionResult> Start(int id)
        {
            var record = await _context.GatePass.FindAsync(id);
            if (record == null) return NotFound();

            record.FromDate = DateTime.Now;
            record.Status = "Started";

            await _context.SaveChangesAsync();

            return Ok();
        }

        // STOP
        [HttpPost]
        public async Task<IActionResult> Stop(int id)
        {
            var record = await _context.GatePass.FindAsync(id);
            if (record == null) return NotFound();

            record.ToDate = DateTime.Now;
            record.Status = "Expired";

            await _context.SaveChangesAsync();
            await _graceService.EvaluateGraceGatePass(record.EmployeeId, TimeOnly.FromDateTime(record.FromDate), TimeOnly.FromDateTime(record.ToDate));
            return Ok();
        }

        #endregion
    }
}
