using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;

namespace HRMS2.Controllers
{
    public class LeaveApplyController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly IWebHostEnvironment _environment;
        private readonly PermissionHelper _permissionHelper;
        private readonly LeaveTransactionService _transactionService;
        private readonly ApprovalAccessService _access;

        public LeaveApplyController(
            HRMSDbContext context,
            IWebHostEnvironment environment,
            PermissionHelper permissionHelper,
            LeaveTransactionService transactionService,
            ApprovalAccessService access)
        {
            _db = context;
            _environment = environment;
            _permissionHelper = permissionHelper;
            _transactionService = transactionService;
            _access = access;
        }

        // ========================== LIST (existing code you already have) ==========================
        // ... keep your List() / ApproveReject() as you already wrote ...
        [HttpGet]
        public async Task<IActionResult> List()
        {
            // Permission Check
            var pageId = await _db.Pages.Where(p => p.PageName == "Leave Apply").Select(p => p.PageID).FirstOrDefaultAsync();
            if (pageId == Guid.Empty) return NotFound("Page not found.");

            ViewBag.CanAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            ViewBag.CanEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            ViewBag.CanDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            ViewBag.CanView = await _permissionHelper.HasPermissionAsync(pageId, 4);

            if (!ViewBag.CanView)
                return RedirectToAction("AccessDenied", "Login");

            // Logged User Info
            int loggedUserId = _db.Users
    .Where(u => u.Username == User.Identity.Name)
    .Select(u => u.UserID)
    .FirstOrDefault();
            //string loggedUserId = User.Identity?.Name ?? "";
            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserID == loggedUserId);
            var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            int loggedRoleId = user.RoleId;
            string roleName = role?.RoleName ?? "";

            List<LeaveApply> leaves = new();
            string filterStatus = HttpContext.Request.Query["status"].ToString();
            if (string.IsNullOrWhiteSpace(filterStatus))
                filterStatus = "All";

            ViewBag.FilterStatus = filterStatus; // send to View for active button highlight

            // 🔥 HR / Global HR / Admin / Supervisor / Employee leave visibility
            if (roleName == "Admin" || roleName == "Super Admin")
            {
                leaves = await _db.LeaveApply.ToListAsync();
            }
            else if (roleName == "HR")

            {
                var loc = await _db.LocationMasters.FirstOrDefaultAsync(l => l.LocationId == user.Locationid);

                if (loc?.IsGlobal == true)
                {
                    leaves = await _db.LeaveApply.Where(l =>
    _db.Employees.Any(e =>
        e.Id == l.EmployeeID &&
        e.EmploymentDetails != null &&
        e.EmploymentDetails.LocationId == user.Locationid
    )).ToListAsync();

                }
                //   leaves = await _db.LeaveApply.Where(l => _db.Employees.Any(e => e.EmployeeCode == l.EmployeeID && e.EmploymentDetails.CompanyId == user.CompanyId)).ToListAsync();
                else
                    leaves = await _db.LeaveApply.Where(l =>
    _db.Employees.Any(e =>
        e.Id == l.EmployeeID &&
        e.EmploymentDetails != null &&
        e.EmploymentDetails.LocationId == user.Locationid
    )).ToListAsync();

                //  leaves = await _db.LeaveApply.Where(l => _db.Employees.Any(e => e.EmployeeCode == l.EmployeeID && e.EmploymentDetails.LocationId == user.Locationid)).ToListAsync();
            }
            else
            {
                leaves = await _db.LeaveApply.Where(l =>
                    l.EmployeeID == loggedUserId ||
                    _db.Employees.Any(e =>
                        e.EmploymentDetails.ReportingManager.Id == loggedUserId &&
                        e.Id == l.EmployeeID
                    )
                ).ToListAsync();
            }
            var loggedEmployee = await _db.Employees
    .Include(x => x.EmploymentDetails)
    .FirstOrDefaultAsync(x =>
        x.EmployeeCode == user.Username);

            int loggedEmployeeId = loggedEmployee?.Id ?? 0;

            foreach (var leave in leaves)
            {
                bool ownEntry =
                    leave.EmployeeID == loggedEmployeeId;

                bool canView =
                    await _access.CanViewEmployee(
                        59,
                        loggedUserId,
                        loggedRoleId,
                        leave.EmployeeID);

                if (!ownEntry && !canView)
                    continue;

                leave.CanApprove =
                    await _access.CanApprove(
                        59,
                        leave.id,
                        loggedRoleId,
                        leave.EmployeeID);

                if (ownEntry)
                    leave.CanApprove = false;

                if (leave.ApprovalStatus == "Rejected" ||
                    leave.ApprovalStatus == "Approved")
                {
                    leave.CanApprove = false;
                }
            }

            //       foreach (var leave in leaves)
            //       {
            //           leave.CanApprove = false;


            //           if (leave.EmployeeID == loggedUserId)
            //               continue;
            //           if (leave.ApprovalStatus != "Pending")
            //               continue;

            //           var emp = await _db.Employees
            //.Include(e => e.EmploymentDetails)
            //.ThenInclude(ed => ed.ReportingManager)
            //.FirstOrDefaultAsync(e => e.Id == leave.EmployeeID);

            //           if (emp?.EmploymentDetails == null)
            //               continue;


            //           var config = await _db.ApprovalConfigurations.FirstOrDefaultAsync(c =>
            //               c.CompanyId == emp.EmploymentDetails.CompanyId &&
            //               c.LocationId == emp.EmploymentDetails.LocationId &&
            //               c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
            //               c.ApprovalTypeId == 59 &&
            //               c.IsActive
            //           );

            //           if (config == null)
            //               continue;

            //           var approvers = System.Text.Json.JsonSerializer
            //               .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

            //           if (approvers == null)
            //               continue;

            //           var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);
            //           if (myRole == null)
            //               continue;

            //           var history = await _db.LeaveApprovalHistory
            //               .Where(h => h.LeaveId == leave.id)
            //               .ToListAsync();

            //           bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;


            //           if (sameLevel)
            //           {
            //               if (!history.Any())
            //                   leave.CanApprove = true;

            //               continue;
            //           }


            //           var approvedLevels = history
            //               .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
            //               .Distinct()
            //               .ToList();

            //           int lowestLevel = approvers.Min(a => a.Level);

            //           if (!approvedLevels.Any())
            //           {
            //               if (myRole.Level == lowestLevel)
            //                   leave.CanApprove = true;

            //               continue;
            //           }

            //           int highestApproved = approvedLevels.Max();

            //           int nextLevel = approvers
            //               .Where(a => a.Level > highestApproved)
            //               .Select(a => a.Level)
            //               .OrderBy(x => x)
            //               .FirstOrDefault();

            //           if (myRole.Level == nextLevel)
            //               leave.CanApprove = true;
            //       }


            if (filterStatus != "All")
            {
                leaves = leaves.Where(x => x.ApprovalStatus == filterStatus).ToList();
            }
            var departments = await _db.DepartmentMasters.ToListAsync();
            var leaveTypes = await _db.LookupDetails.ToListAsync();

            foreach (var l in leaves)
            {

                l.DepartmentName = departments
                    .FirstOrDefault(d => d.DepartmentId == l.DepartmentID)?.DepartmentName ?? "";

                var lt = leaveTypes.FirstOrDefault(t => t.Id == l.LeaveTypeID);
                if (lt != null)
                    l.LeaveTypeName = lt.DetailName;
            }

            var lookupData = await _db.LookupDetails
           .Join(_db.Lookups,
               d => d.RefLookupId,
               l => l.id,
               (d, l) => new { d.Id, d.DetailName, l.LookupCode }
           )
           .ToListAsync();

            foreach (var l in leaves)
            {
                var lookup = lookupData.FirstOrDefault(x => x.Id == l.LeaveTypeID);
                l.LeaveTypeLookupCode = lookup?.LookupCode;
            }

            return View(leaves);
        }



        public IActionResult Index()
        {
            string loggedUser = User.Identity?.Name ?? "";

            var user = _db.Users.FirstOrDefault(u => u.Username == loggedUser);
            if (user == null) return View();

            var role = _db.Roles.FirstOrDefault(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            Employee emp = null;

            if (roleName != "Admin" && roleName != "Super Admin")
            {
                emp = _db.Employees
    .Include(e => e.EmploymentDetails)
    .ThenInclude(ed => ed.Department)
    .FirstOrDefault(e => e.EmployeeCode == user.Username);


                if (emp == null)
                {
                    TempData["Error"] = "Employee mapping not found.";
                    return View();
                }
            }

            string loggedEmpCode = emp?.EmployeeCode ?? "";
            int? loggedLocationId = emp?.EmploymentDetails.LocationId;

            List<Employee> employeesList = new();


            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employeesList = _db.Employees
                    .Where(e => e.Status == "Active")
                    .ToList();
            }
            else if (roleName == "HR")
            {
                var loc = _db.LocationMasters
                    .FirstOrDefault(l => l.LocationId == loggedLocationId);

                if (loc != null && loc.IsGlobal)
                {
                    var globalLocIds = _db.LocationMasters
                        .Where(l => l.IsGlobal)
                        .Select(l => l.LocationId)
                        .ToList();

                    employeesList = _db.Employees
                        .Where(e =>
                            globalLocIds.Contains(e.EmploymentDetails.LocationId) &&
                            e.Status == "Active")
                        .ToList();
                }
                else
                {
                    employeesList = _db.Employees
                        .Where(e =>
                            e.EmploymentDetails.LocationId == loggedLocationId &&
                            e.Status == "Active")
                        .ToList();
                }
            }
            else if (roleName == "Supervisor")
            {
                employeesList = _db.Employees
                    .Where(e =>
                        e.Status == "Active" &&
                        (e.EmployeeCode == loggedEmpCode ||
                         e.EmploymentDetails.ReportingManager.EmployeeCode == loggedEmpCode))
                    .ToList();
            }
            else
            {
                // Employee
                employeesList = _db.Employees
                    .Where(e => e.EmployeeCode == loggedEmpCode && e.Status == "Active")
                    .ToList();
            }


            ViewBag.Employees = employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    //Value = e.EmployeeCode,
                    Value = e.Id.ToString(),
                    Text = $"{e.EmployeeCode} - {e.GetFullName()}"
                })
                .ToList();

            ViewBag.SelectedEmployee = emp?.Id;
            ViewBag.EmployeeCode = loggedEmpCode;

            ViewBag.EmployeeName = emp?.GetFullName() ?? "";
            var dept = _db.EmploymentDetails
      .Where(ed => ed.Employee.EmployeeCode == loggedEmpCode)
      .Select(ed => new
      {
          ed.DepartmentId,
          DepartmentName = ed.Department.DepartmentName
      })
      .FirstOrDefault();

            ViewBag.DepartmentId = dept?.DepartmentId;
            ViewBag.Department = dept?.DepartmentName ?? "";

            ViewBag.LeaveTypes = GetLookupByCode("LKP0012");

            if (emp != null)
                LoadLeaveBalance(emp.Id);

            return View();
        }



        private void LoadLeaveBalance(int empCode)
        {
            var balances = _db.LeaveBalanceDetails
             .Where(lb => lb.EmployeeId == empCode)
                .Select(lb => new
                {
                    LeaveName = _db.LookupDetails
                        .Where(ld => ld.Id == lb.LeaveDetailId)
                        .Select(ld => ld.DetailName)
                        .FirstOrDefault(),
                    lb.LeaveCount
                })
                .ToList();

            ViewBag.LeaveBalances = balances;
        }
        private void LoadPageForReturn(int empCode)
        {
            var emp = _db.Employees.FirstOrDefault(e => e.Id == empCode);

            ViewBag.EmployeeCode = emp?.EmployeeCode ?? "";
            ViewBag.EmployeeName = emp?.GetFullName() ?? "";
            //ViewBag.Department = emp?.EmploymentDetails?.Department?.DepartmentName ?? "";
            //ViewBag.DepartmentId = emp?.EmploymentDetails?.DepartmentId;
            var dept = _db.EmploymentDetails
    .Where(ed => ed.Employee.Id == empCode)
    .Select(ed => new
    {
        ed.DepartmentId,
        DepartmentName = ed.Department.DepartmentName
    })
    .FirstOrDefault();

            ViewBag.DepartmentId = dept?.DepartmentId;
            ViewBag.Department = dept?.DepartmentName ?? "";

            ViewBag.Employees = _db.Employees
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.EmployeeCode} - {e.GetFullName()}"
                })
                .ToList();

            ViewBag.LeaveTypes = GetLookupByCode("LKP0012");

            if (emp != null)
                LoadLeaveBalance(empCode);

            ViewBag.SelectedEmployee = empCode;
        }

        [HttpGet]
        public JsonResult GetLeaveBalance(int empCode)
        {
            var balances = _db.LeaveBalanceDetails
        .Where(lb => lb.EmployeeId == empCode && lb.LeaveDetailId != 63)
                .Select(lb => new
                {
                    leaveName = _db.LookupDetails
                                  .Where(ld => ld.Id == lb.LeaveDetailId)
                                  .Select(ld => ld.DetailName)
                                  .FirstOrDefault(),
                    leaveCount = lb.LeaveCount
                })
                .ToList();

            return Json(balances);
        }
        [HttpGet]
        public JsonResult GetEmployeeDetailsByCode(int empCode)
        {

            var emp = _db.Employees.FirstOrDefault(e => e.Id == empCode);

            if (emp == null)
                return Json(null);

            var dept = _db.EmploymentDetails
                .Where(ed => ed.Employee.Id == empCode)
                .Select(ed => new
                {
                    ed.DepartmentId,
                    DepartmentName = ed.Department.DepartmentName
                })
                .FirstOrDefault();

            return Json(new
            {
                fullName = emp.GetFullName(),
                department = dept?.DepartmentName ?? "",
                departmentId = dept?.DepartmentId
            });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromForm] LeaveApply model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Please fill all required fields.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }
                var emp = await _db.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(x => x.Id == model.EmployeeID);

                if (emp?.EmploymentDetails == null)
                {
                    TempData["Error"] = "Employment details not found.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }


                int leaveLookupId = model.LeaveTypeID;
                int categoryId = emp.EmploymentDetails.EmployeeCategoryId ?? 0;

                var policy = await _db.LeaveMasters.FirstOrDefaultAsync(x =>
                    x.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
                    x.Ref_LocationId == emp.EmploymentDetails.LocationId &&
                    x.Ref_CategoryId == categoryId &&
                    x.LeaveName == leaveLookupId &&
                    x.IsActive);

                if (policy == null)
                {
                    TempData["Error"] = "Leave policy not found.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                bool existsSameDate = await _db.LeaveApply
                    .AnyAsync(x => x.EmployeeID == emp.Id &&
                                   x.ApprovalStatus != "Rejected" &&
                                   (
                                       (model.StartDate <= x.EndDate && model.EndDate >= x.StartDate)
                                   ));

                if (existsSameDate)
                {
                    TempData["Error"] = "Leave already applied for the same date or overlapping period.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                var lastLeave = await _db.LeaveApply
                    .Where(x => x.EmployeeID == emp.Id)
                    .OrderByDescending(x => x.EndDate)
                    .FirstOrDefaultAsync();

                if (lastLeave != null && policy.ClubbingOfLeaves == false)
                {
                    var lastPolicy = await _db.LeaveMasters
                        .FirstOrDefaultAsync(x => x.LeaveName == lastLeave.LeaveTypeID);

                    // If LeaveType is NOT NULL → restricted leave list
                    if (!string.IsNullOrEmpty(policy.LeaveType))
                    {
                        var restrictedIds = policy.LeaveType.Split(',').Select(int.Parse).ToList();

                        if (restrictedIds.Contains(lastLeave.LeaveTypeID))
                        {
                            TempData["Error"] = "This leave cannot be clubbed with your last leave type.";
                            LoadPageForReturn(model.EmployeeID);
                            return RedirectToAction("Index");
                        }
                    }
                }

                // -------- Duration calculation --------------
                double totalDays = (model.EndDate - model.StartDate).TotalDays + 1;
                model.Duration = model.DayType == "Half" ? totalDays * 0.5 : totalDays;

                if (model.DayType == "Half" && !policy.HalfDayApplicable)
                {
                    TempData["Error"] = "Half-day leave not allowed.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                if (policy.MaxLeavesOneTime.HasValue &&
                    (decimal)model.Duration > policy.MaxLeavesOneTime.Value)
                {
                    TempData["Error"] = $"You cannot apply more than {policy.MaxLeavesOneTime.Value} days.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                // -------- Balance Check -----------
                var balance = await _db.LeaveBalanceDetails
                    .FirstOrDefaultAsync(x => x.EmployeeId == emp.Id &&
                                              x.LeaveDetailId == leaveLookupId);

                decimal available = balance?.LeaveCount ?? 0;

                if (!policy.NegativeBalanceAllow && model.Duration > (double)available)
                {
                    TempData["Error"] = $"Insufficient balance. Available: {available}";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                // -------- Deduction ----------------
                if (balance == null)
                {
                    balance = new LeaveBalanceDetail
                    {
                        EmployeeId = emp.Id,
                        EmpName = $"{emp.GetFullName()}",
                        LeaveDetailId = leaveLookupId,
                        LeaveCount = 0
                    };
                    _db.LeaveBalanceDetails.Add(balance);
                }

                // balance.LeaveCount -= (decimal)model.Duration;
                decimal previousBalance = balance.LeaveCount;

                balance.LeaveCount -= (decimal)model.Duration;

                if (!policy.NegativeBalanceAllow && balance.LeaveCount < 0)
                    balance.LeaveCount = 0;

                // -------- Save leave -----------------
                model.EmployeeName = $"{emp.GetFullName()}";
                model.ApprovalStatus = "Pending";
                if (model.AttachmentFile != null)
                {
                    string ext = Path.GetExtension(model.AttachmentFile.FileName);
                    string uniqueName = $"{model.EmployeeID}_{model.LeaveTypeID}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    string folder = Path.Combine(_environment.WebRootPath, "Uploads/SpecialLeaves");

                    if (!Directory.Exists(folder))
                        Directory.CreateDirectory(folder);

                    string filePath = Path.Combine(folder, uniqueName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.AttachmentFile.CopyToAsync(stream);
                    }

                    model.Attachment = uniqueName; // DB save
                }
                // -------- Save leave -----------------
                model.EmployeeName = $"{emp.GetFullName()}";
                model.ApprovalStatus = "Pending";


                // FILE UPLOAD
                model.Attachment = await SaveAttachmentAsync(
                    model.AttachmentFile,
                    model.EmployeeID,
                    model.LeaveTypeID
                );
                _db.LeaveApply.Add(model);

                await _transactionService.AddTransaction(
                   emp.Id,
                   leaveLookupId,
                   previousBalance,
                   0,
                   (decimal)model.Duration,
                   balance.LeaveCount,
                   "LEAVE_APPLY",
                   $"Leave applied from {model.StartDate:dd-MM-yyyy} to {model.EndDate:dd-MM-yyyy}"
               );
                await _db.SaveChangesAsync();

                TempData["Success"] = "Leave applied successfully!";
                return RedirectToAction("List");
            }
            catch
            {
                TempData["Error"] = "Something went wrong.";
                LoadPageForReturn(model.EmployeeID);
                return RedirectToAction("Index");
            }
        }



        private List<SelectListItem> GetLookupByCode(string code)
        {
            var lookup = _db.Lookups.FirstOrDefault(l => l.LookupCode == code && l.Status);
            if (lookup == null) return new List<SelectListItem>();

            return _db.LookupDetails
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
        public async Task<IActionResult> ApproveReject(
    [FromBody] ApproveRequest data)
        {
            try
            {
                var leave =
                    await _db.LeaveApply
                    .FirstOrDefaultAsync(
                        x => x.id == data.id);

                if (leave == null)
                    return Json(new
                    {
                        success = false
                    });

                if (leave.ApprovalStatus == "Rejected")
                {
                    return Json(new
                    {
                        success = false,
                        message = "Already rejected"
                    });
                }

                int loggedUserId =
                    _db.Users
                    .Where(x =>
                    x.Username ==
                    User.Identity.Name)
                    .Select(x => x.UserID)
                    .FirstOrDefault();

                var user =
                    await _db.Users
                    .FirstOrDefaultAsync(
                    x => x.UserID ==
                    loggedUserId);

                var role =
                    await _db.Roles
                    .FirstOrDefaultAsync(
                    x => x.RoleID ==
                    user.RoleId);

                var emp =
                    await _db.Employees
                    .Include(x =>
                    x.EmploymentDetails)
                    .FirstOrDefaultAsync(
                    x => x.Id ==
                    leave.EmployeeID);

                var config =
                    await _db.ApprovalConfigurations
                    .FirstOrDefaultAsync(c =>

                    c.CompanyId ==
                    emp.EmploymentDetails.CompanyId &&

                    c.LocationId ==
                    emp.EmploymentDetails.LocationId &&

                    c.EmployeeCategoryT1 ==
                    emp.EmploymentDetails.EmployeeCategoryId &&

                    c.ApprovalTypeId == 59 &&

                    c.IsActive);

                if (config == null)
                    return Json(new
                    {
                        success = false
                    });

                var approvers =
                    System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>
                    (config.ApproverT1Json);

                bool allowed =
                    approvers.Any(
                    x => x.RoleID ==
                    role.RoleID);

                if (!allowed)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                        "No approval rights"
                    });
                }

                bool alreadyApproved =
                    await _db
                    .LeaveApprovalHistory
                    .AnyAsync(x =>

                    x.LeaveId ==
                    leave.id &&

                    x.ApproverRoleId ==
                    role.RoleID);

                if (alreadyApproved)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                        "Already approved"
                    });
                }


                // REJECT

                if (data.status == "Rejected")
                {
                    leave.ApprovalStatus =
                        "Rejected";

                    var balance =
                        await _db
                        .LeaveBalanceDetails
                        .FirstOrDefaultAsync(x =>

                        x.EmployeeId ==
                        leave.EmployeeID &&

                        x.LeaveDetailId ==
                        leave.LeaveTypeID);

                    if (balance != null)
                        balance.LeaveCount +=
                            (decimal)leave.Duration;


                    _db.LeaveApprovalHistory.Add(
                    new LeaveApprovalHistory
                    {
                        LeaveId = leave.id,
                        ApproverUserId =
                        user.UserID,

                        ApproverRoleId =
                        role.RoleID,

                        ApproverRoleName =
                        role.RoleName,

                        Action = "Rejected",

                        Remarks =
                        data.remarks,

                        ActionDate =
                        DateTime.Now
                    });
                }

                else
                {
                    _db.LeaveApprovalHistory.Add(
                    new LeaveApprovalHistory
                    {
                        LeaveId = leave.id,
                        ApproverUserId =
                        user.UserID,

                        ApproverRoleId =
                        role.RoleID,

                        ApproverRoleName =
                        role.RoleName,

                        Action = "Approved",

                        Remarks =
                        data.remarks,

                        ActionDate =
                        DateTime.Now
                    });


                    int totalApprovers =
                        approvers
                        .Select(x => x.RoleID)
                        .Distinct()
                        .Count();


                    int totalApproved =
                        await _db
                        .LeaveApprovalHistory
                        .Where(x =>

                        x.LeaveId ==
                        leave.id &&

                        x.Action ==
                        "Approved")

                        .Select(x =>
                        x.ApproverRoleId)

                        .Distinct()
                        .CountAsync();

                    totalApproved += 1;


                    bool overrideRole =
                        role.RoleID ==
                        config.ApproverT1OverrideRoleId;


                    if (overrideRole)
                    {
                        leave.ApprovalStatus =
                            "Approved";

                        await _db.SaveChangesAsync();

                        return Json(new
                        {
                            success = true,
                            message =
                            "Override approval completed"
                        });
                    }

                    else
                    {
                        if (totalApproved >=
                            totalApprovers)
                        {
                            leave.ApprovalStatus =
                                "Approved";
                        }
                        else
                        {
                            leave.ApprovalStatus =
                                "Pending";
                        }
                    }
                }

                await _db.SaveChangesAsync();

                return Json(new
                {
                    success = true
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
        //    [HttpPost]
        //    [Route("LeaveApply/ApproveReject")]
        //    public async Task<IActionResult> ApproveReject([FromBody] ApproveRequest data)
        //    {
        //        try
        //        {
        //            var leave = await _db.LeaveApply.FindAsync(data.id);
        //            if (leave == null)
        //                return Json(new { success = false, message = "Leave not found" });
        //            int loggedUserId = _db.Users
        //.Where(u => u.Username == User.Identity.Name)
        //.Select(u => u.UserID)
        //.FirstOrDefault();
        //            // string loggedUsername = User.Identity?.Name ?? "";
        //            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserID == loggedUserId);
        //            var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

        //            var emp = await _db.Employees
        //    .Include(e => e.EmploymentDetails)
        //    .FirstOrDefaultAsync(e => e.Id == leave.EmployeeID);

        //            if (emp?.EmploymentDetails == null)
        //                return Json(new { success = false, message = "Employment details missing" });


        //            var config = await _db.ApprovalConfigurations.FirstOrDefaultAsync(c =>
        //                c.CompanyId == emp.EmploymentDetails.CompanyId &&
        //                c.LocationId == emp.EmploymentDetails.LocationId &&
        //                c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
        //                c.ApprovalTypeId == 59 &&
        //                c.IsActive
        //            );

        //            if (config == null)
        //                return Json(new { success = false, message = "Approval configuration not found" });

        //            var approvers = System.Text.Json.JsonSerializer
        //                .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

        //            if (approvers == null || !approvers.Any())
        //                return Json(new { success = false, message = "Approvers not configured" });


        //            if (data.status == "Rejected")
        //            {
        //                var balance = await _db.LeaveBalanceDetails.FirstOrDefaultAsync(x =>
        //                    x.EmployeeId == leave.EmployeeID && x.LeaveDetailId == leave.LeaveTypeID);

        //                if (balance != null)
        //                    balance.LeaveCount += (decimal)leave.Duration;

        //                leave.ApprovalStatus = "Rejected";
        //            }
        //            else // 🟢 APPROVE
        //            {
        //                var history = await _db.LeaveApprovalHistory
        //                    .Where(x => x.LeaveId == leave.id)
        //                    .ToListAsync();

        //                bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

        //                if (sameLevel)
        //                {
        //                    leave.ApprovalStatus = "Approved";
        //                }
        //                else
        //                {
        //                    var approvedLevels = history
        //                        .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
        //                        .Distinct()
        //                        .ToList();

        //                    int maxLevel = approvers.Max(a => a.Level);

        //                    leave.ApprovalStatus =
        //                        approvedLevels.Count + 1 >= maxLevel ? "Approved" : "Pending";
        //                }
        //            }

        //            leave.ApproverRemarks = data.remarks;
        //            leave.ApprovalDate = DateTime.Now;

        //            _db.LeaveApprovalHistory.Add(new LeaveApprovalHistory
        //            {
        //                LeaveId = leave.id,
        //                ApproverUserId = loggedUserId,
        //                ApproverRoleId = user.RoleId,
        //                ApproverRoleName = role?.RoleName,
        //                Action = data.status,
        //                Remarks = data.remarks,
        //                ActionDate = DateTime.UtcNow
        //            });

        //            await _db.SaveChangesAsync();

        //            return Json(new { success = true, message = "Leave " + data.status + " successfully." });
        //        }
        //        catch (Exception ex)
        //        {
        //            return Json(new { success = false, message = ex.Message });
        //        }
        //    }


        public async Task<IActionResult> Delete(int id)
        {
            var leave = await _db.LeaveApply.FindAsync(id);
            if (leave == null)
            {
                TempData["Error"] = "Leave not found.";
                return RedirectToAction("List");
            }

            if (leave.ApprovalStatus == "Pending" || leave.ApprovalStatus == "Approved")
            {
                var balance = await _db.LeaveBalanceDetails.FirstOrDefaultAsync(x =>
                    x.EmployeeId == leave.EmployeeID && x.LeaveDetailId == leave.LeaveTypeID);

                if (balance != null) balance.LeaveCount += (decimal)leave.Duration;
            }

            _db.LeaveApply.Remove(leave);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Leave deleted and balance reversed!";
            return RedirectToAction("List");
        }



        public IActionResult Edit(int id)
        {
            var leave = _db.LeaveApply.FirstOrDefault(x => x.id == id);
            if (leave == null)
            {
                TempData["Error"] = "Leave record not found.";
                return RedirectToAction("List");
            }
            var emp = _db.Employees
    .Include(e => e.EmploymentDetails)
    .ThenInclude(ed => ed.Department)
    .FirstOrDefault(e => e.Id == leave.EmployeeID);


            // var emp = _db.Employees.FirstOrDefault(e => e.EmployeeCode == leave.EmployeeID);

            ViewBag.Employees = _db.Employees
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.EmployeeCode} - {e.GetFullName()}"
                })
                .ToList();

            ViewBag.Department = emp?.EmploymentDetails?.Department?.DepartmentName ?? "";
            ViewBag.DepartmentId = emp?.EmploymentDetails?.DepartmentId;

            ViewBag.LeaveTypes = GetLookupByCode("LKP0012");
            LoadLeaveBalance(leave.EmployeeID);
            ViewBag.SelectedEmployee = leave.EmployeeID;

            return View("Edit", leave);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(LeaveApply model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Please fill all required fields.";
                    LoadPageForReturn(model.EmployeeID);
                    return View(model);
                }

                var leave = await _db.LeaveApply.FindAsync(model.id);
                if (leave == null)
                {
                    TempData["Error"] = "Leave record not found.";
                    return RedirectToAction("List");
                }

                if (leave.ApprovalStatus == "Approved")
                {
                    TempData["Error"] = "Approved leave cannot be modified.";
                    return RedirectToAction("List");
                }
                var emp = await _db.Employees
    .Include(e => e.EmploymentDetails)
    .FirstOrDefaultAsync(x => x.Id == model.EmployeeID);

                if (emp?.EmploymentDetails == null)
                {
                    TempData["Error"] = "Employment details not found.";
                    return RedirectToAction("List");
                }



                int leaveLookupId = model.LeaveTypeID;

                var policy = await _db.LeaveMasters.FirstOrDefaultAsync(x =>
                    x.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
                    x.Ref_LocationId == emp.EmploymentDetails.LocationId &&
                    x.Ref_CategoryId == emp.EmploymentDetails.EmployeeCategoryId &&
                    x.LeaveName == leaveLookupId &&
                    x.IsActive);

                if (policy == null)
                {
                    TempData["Error"] = "Leave policy not found.";
                    return RedirectToAction("List");
                }

                // ---------------- Same date / overlapping leave (excluding current record) ----------------
                bool existsSameDate = await _db.LeaveApply
                    .AnyAsync(x => x.EmployeeID == emp.Id &&
                                   x.id != model.id &&
                                   x.ApprovalStatus != "Rejected" &&
                                   (model.StartDate <= x.EndDate && model.EndDate >= x.StartDate));

                if (existsSameDate)
                {
                    TempData["Error"] = "Leave already applied for the same or overlapping period.";
                    return RedirectToAction("List");
                }

                // ---------------- Clubbing Validation ----------------
                var lastLeave = await _db.LeaveApply
                    .Where(x => x.EmployeeID == emp.Id && x.id != model.id)
                    .OrderByDescending(x => x.EndDate)
                    .FirstOrDefaultAsync();

                if (lastLeave != null && policy.ClubbingOfLeaves == false)
                {
                    if (!string.IsNullOrEmpty(policy.LeaveType))
                    {
                        var restrictedIds = policy.LeaveType.Split(',').Select(int.Parse).ToList();
                        if (restrictedIds.Contains(lastLeave.LeaveTypeID))
                        {
                            TempData["Error"] = "This leave cannot be clubbed with your last leave type.";
                            return RedirectToAction("List");
                        }
                    }
                }

                // -------- Duration calculation --------------
                double totalDays = (model.EndDate - model.StartDate).TotalDays + 1;
                double newDuration = (model.DayType == "Half") ? totalDays * 0.5 : totalDays;

                if (model.DayType == "Half" && !policy.HalfDayApplicable)
                {
                    TempData["Error"] = "Half-day leave not allowed.";
                    return RedirectToAction("List");
                }

                if (policy.MaxLeavesOneTime.HasValue &&
                    (decimal)newDuration > policy.MaxLeavesOneTime.Value)
                {
                    TempData["Error"] = $"You cannot apply more than {policy.MaxLeavesOneTime.Value} days.";
                    return RedirectToAction("List");
                }

                // -------- Balance Check & Re-adjust -------------
                var balance = await _db.LeaveBalanceDetails
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeId == emp.Id &&
                        x.LeaveDetailId == leaveLookupId);

                decimal availableBefore = balance?.LeaveCount ?? 0;

                // 🟢 revert the old deducted duration
                if (balance != null)
                    balance.LeaveCount += (decimal)leave.Duration;

                // 🔴 check new balance after update
                if (!policy.NegativeBalanceAllow && newDuration > (double)balance.LeaveCount)
                {
                    TempData["Error"] = $"Insufficient balance. Available: {balance.LeaveCount}";
                    return RedirectToAction("List");
                }

                // 🟢 deduct the new duration
                balance.LeaveCount -= (decimal)newDuration;
                if (!policy.NegativeBalanceAllow && balance.LeaveCount < 0)
                    balance.LeaveCount = 0;

                // -------- UPDATE values in DB (final save) --------
                leave.LeaveTypeID = model.LeaveTypeID;
                leave.StartDate = model.StartDate;
                leave.EndDate = model.EndDate;
                leave.DayType = model.DayType;
                leave.HalfDayType = model.HalfDayType;
                leave.Reason = model.Reason;
                leave.Duration = newDuration;
                leave.Attachment = await SaveAttachmentAsync(
    model.AttachmentFile,
    model.EmployeeID,
    model.LeaveTypeID,
    leave.Attachment   //old file
);
               
                await _db.SaveChangesAsync();

                TempData["Success"] = "Leave updated successfully!";
                return RedirectToAction("List");
            }
            catch
            {
                TempData["Error"] = "Something went wrong.";
                return RedirectToAction("List");
            }
        }
        private async Task<string?> SaveAttachmentAsync(
    IFormFile file,
    int employeeId,
    int leaveTypeId,
    string? oldFileName = null)
        {
            if (file == null || file.Length == 0)
                return oldFileName;

            string ext = Path.GetExtension(file.FileName);
            string uniqueName = $"{employeeId}_{leaveTypeId}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
            string folder = Path.Combine(_environment.WebRootPath, "Uploads/SpecialLeaves");

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string newPath = Path.Combine(folder, uniqueName);

            using (var stream = new FileStream(newPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // delete old file
            if (!string.IsNullOrEmpty(oldFileName))
            {
                string oldPath = Path.Combine(folder, oldFileName);
                if (System.IO.File.Exists(oldPath))
                    System.IO.File.Delete(oldPath);
            }

            return uniqueName; 
        }

        private class ApproverRoleLevel
        {
            public int RoleID { get; set; }
            public int Level { get; set; }
        }
    }

    public class ApproveRequest
    {
        public int id { get; set; }
        public string status { get; set; }
        public string remarks { get; set; }
    }
}
