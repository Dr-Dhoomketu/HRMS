
using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class ExpenseAdvanceController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly ApprovalAccessService _access;
        public ExpenseAdvanceController(HRMSDbContext context,ApprovalAccessService access)
        {
            _context = context;
            _access = access;
        }
        public IActionResult Index()
        {
            return View();
        }
        public async Task<IActionResult> List()
        {
            int loggedUserId = _context.Users
                .Where(u => u.Username == User.Identity.Name)
                .Select(u => u.UserID)
                .FirstOrDefault();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserID == loggedUserId);

            if (user == null)
                return RedirectToAction("Login", "Login");

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            int loggedRoleId = user.RoleId;

            // ================= LOGGED EMPLOYEE =================
            var loggedEmployee = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(e => e.EmployeeCode == user.Username);

            int loggedEmployeeId = loggedEmployee?.Id ?? 0;

            // ================= GLOBAL LOCATION =================
            bool isGlobal = await _context.LocationMasters
                .Where(x => x.LocationId == user.Locationid)
                .Select(x => x.IsGlobal)
                .FirstOrDefaultAsync();

            // ================= ALL RECORDS =================
            var allRecords = await _context.ExpenseAdvance
                .Include(x => x.Employee)
                .ThenInclude(e => e.EmploymentDetails)
                .ToListAsync();

            List<ExpenseAdvance> records = new();
            foreach (var rec in allRecords)
            {
                // =====================
                // Own entry always visible
                // =====================

                bool ownEntry =
                rec.EmpId ==
                loggedEmployeeId;


                bool canView =
                await _access
                .CanViewEmployee(

                124,

                loggedUserId,

                loggedRoleId,

                rec.EmpId
                );


                // if not own entry and no access -> skip

                if (!ownEntry && !canView)
                    continue;



                rec.CanApprove =
                await _access
                .CanApprove(

                124,

                rec.Id,

                loggedRoleId,

                rec.EmpId);



                // applicant never approves own request

                if (ownEntry)
                    rec.CanApprove = false;



                records.Add(rec);
            }
            // ================= CITY CATEGORY =================

            var cityCategories =
            await _context.LookupDetails
            .ToListAsync();

            var employees =
            await _context.Employees

            .Include(e =>
            e.EmploymentDetails)

            .ThenInclude(x =>
            x.Designation)

            .ToListAsync();



            foreach (var rec in records)
            {

                var emp =
                employees
                .FirstOrDefault(
                x => x.Id
                ==
                rec.EmpId);


                if (emp != null)
                {

                    rec.EmployeeName =

                    (emp.FirstName ?? "")
                    + " " +
                    (emp.LastName ?? "");



                    rec.EmployeeCode =
                    emp.EmployeeCode;



                    rec.DesignationName =

                    emp.EmploymentDetails
                    ?.Designation
                    ?.DesignationName;

                }



                rec.CityCategoryName =

                cityCategories

                .FirstOrDefault(
                x => x.Id
                ==
                rec.CityCategory)

                ?.DetailName;

            }
            //var cityCategories = await _context.LookupDetails.ToListAsync();

            //foreach (var rec in records)
            //{
            //    rec.CityCategoryName = cityCategories
            //        .FirstOrDefault(c => c.Id == rec.CityCategory)
            //        ?.DetailName;
            //}

            // ================= APPROVE BUTTON =================
            foreach (var rec in records)
            {
                rec.CanApprove = false;

                // own request cannot approve
                if (rec.EmpId == loggedEmployeeId)
                    continue;

                // stop after reject/final approval
                if (rec.ApprovalStatus == "Rejected" ||
                    rec.ApprovalStatus == "Approved")
                    continue;

                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == rec.EmpId);

                if (emp == null)
                    continue;

                var config = await _context.ApprovalConfigurations
                    .FirstOrDefaultAsync(c =>
                        c.CompanyId == emp.EmploymentDetails.CompanyId &&
                        (isGlobal || c.LocationId == emp.EmploymentDetails.LocationId) &&
                        c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                        c.ApprovalTypeId == 124 &&
                        c.IsActive);

                if (config == null ||
                    string.IsNullOrEmpty(config.ApproverT1Json))
                    continue;

                var approvers = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null)
                    continue;

                // role exists in matrix
                bool inMatrix = approvers
                    .Any(a => a.RoleID == loggedRoleId);

                if (!inMatrix)
                    continue;

                // reject stop workflow
                bool rejected = await _context
                    .ExpenseAdvanceApprovalHistory
                    .AnyAsync(x =>
                        x.ExpenseAdvanceId == rec.Id &&
                        x.Action == "Rejected");

                if (rejected)
                    continue;

                // already approved by same role
                bool alreadyApproved = await _context
                    .ExpenseAdvanceApprovalHistory
                    .AnyAsync(x =>
                        x.ExpenseAdvanceId == rec.Id &&
                        x.ApproverRoleId == loggedRoleId);

                if (alreadyApproved)
                    continue;

                // hierarchy check
                bool isReportingManager =
                    emp.EmploymentDetails.ReportingManagerId == loggedEmployeeId;

                bool isHOD =
                    emp.EmploymentDetails.HODId == loggedEmployeeId;

                // can approve
                if (isReportingManager || isHOD)
                {
                    rec.CanApprove = true;
                }
                else
                {
                    rec.CanApprove = true;
                }
            }

            return PartialView("_AdvanceList", records);
        }
        //public async Task<IActionResult> List()
        //{
        //    int loggedUserId = _context.Users
        //        .Where(u => u.Username == User.Identity.Name)
        //        .Select(u => u.UserID)
        //        .FirstOrDefault();

        //    var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == loggedUserId);
        //    var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

        //    int loggedRoleId = user.RoleId;
        //    string roleName = role?.RoleName ?? "";

        //    List<ExpenseAdvance> records = new();

        //    //  ROLE BASED DATA FILTER
        //    if (roleName == "Admin" || roleName == "Super Admin")
        //    {
        //        records = await _context.ExpenseAdvance.ToListAsync();
        //    }
        //    else if (roleName == "HR")
        //    {
        //        records = await _context.ExpenseAdvance
        //            .Where(r => _context.Employees.Any(e =>
        //                e.Id == r.EmpId &&
        //                e.EmploymentDetails.LocationId == user.Locationid))
        //            .ToListAsync();
        //    }
        //    else
        //    {
        //        int employeeId = await _context.Employees
        //            .Where(e => e.Id == loggedUserId)
        //            .Select(e => e.Id)
        //            .FirstOrDefaultAsync();

        //        records = await _context.ExpenseAdvance
        //            .Where(r =>
        //                r.EmpId == employeeId ||
        //                _context.Employees.Any(e =>
        //                    e.Id == r.EmpId &&
        //                    e.EmploymentDetails.ReportingManager.Id == employeeId))
        //            .ToListAsync();
        //    }
        //    // ================= ADD NAME MAPPING ( ADD HERE) =================
        //    var employees = await _context.Employees
        //        .Include(e => e.EmploymentDetails)
        //        .ThenInclude(ed => ed.Designation)
        //        .ToListAsync();

        //    var cityCategories = await _context.LookupDetails
        //        .ToListAsync(); // adjust filter if needed

        //    foreach (var rec in records)
        //    {
        //        var emp = employees.FirstOrDefault(e => e.Id == rec.EmpId);

        //        if (emp != null)
        //        {
        //            rec.EmployeeName = emp.FirstName + " " + emp.LastName;
        //            rec.EmployeeCode = emp.EmployeeCode;
        //            rec.DesignationName = emp.EmploymentDetails?.Designation?.DesignationName;
        //        }

        //        rec.CityCategoryName = cityCategories
        //            .FirstOrDefault(c => c.Id == rec.CityCategory)?.DetailName;
        //    }
        //    // ✅ APPROVAL MATRIX LOGIC
        //    foreach (var rec in records)
        //    {
        //        rec.CanApprove = false;

        //        if (rec.EmpId == loggedUserId)
        //            continue;

        //        if (rec.ApprovalStatus != "Pending")
        //            continue;

        //        var emp = await _context.Employees
        //            .Include(e => e.EmploymentDetails)
        //            .FirstOrDefaultAsync(e => e.Id == rec.EmpId);

        //        if (emp?.EmploymentDetails == null)
        //            continue;

        //        var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
        //            c.CompanyId == emp.EmploymentDetails.CompanyId &&
        //            c.LocationId == emp.EmploymentDetails.LocationId &&
        //            c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
        //            c.ApprovalTypeId == 124 && // expense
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

        //        var history = await _context.ExpenseAdvanceApprovalHistory
        //            .Where(h => h.ExpenseAdvanceId == rec.Id)
        //            .ToListAsync();

        //        bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

        //        if (sameLevel)
        //        {
        //            if (!history.Any())
        //                rec.CanApprove = true;

        //            continue;
        //        }

        //        var approvedLevels = history
        //            .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
        //            .Distinct()
        //            .ToList();

        //        int lowestLevel = approvers.Min(a => a.Level);

        //        if (!approvedLevels.Any())
        //        {
        //            if (myRole.Level == lowestLevel)
        //                rec.CanApprove = true;

        //            continue;
        //        }

        //        int highestApproved = approvedLevels.Max();

        //        int nextLevel = approvers
        //            .Where(a => a.Level > highestApproved)
        //            .Select(a => a.Level)
        //            .OrderBy(x => x)
        //            .FirstOrDefault();

        //        if (myRole.Level == nextLevel)
        //            rec.CanApprove = true;
        //    }

        //    return PartialView("_AdvanceList", records);
        //}
        public IActionResult Create()
        {
            string loggedUser = User.Identity?.Name ?? "";

            var user = _context.Users.FirstOrDefault(u => u.Username == loggedUser);
            var role = _context.Roles.FirstOrDefault(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            var employees = _context.Employees
                .Where(e => e.Status == "Active")
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = e.EmployeeCode + " - " + e.FirstName + " " + e.LastName
                }).ToList();

            ViewBag.Employees = GetEmployeeDropdown();
            ViewBag.RoleName = roleName;

            return View(new ExpenseAdvance());
        }

        [HttpGet]
        public JsonResult GetEmployeeDetails(int empId)
        {
            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.Designation)
                .FirstOrDefault(e => e.Id == empId);

            if (emp == null)
                return Json(null);
            return Json(new
            {
                designationName = emp.EmploymentDetails.Designation?.DesignationName ?? "",
                designationId = emp.EmploymentDetails.DesignationId ?? 0
            });
        }

        // ===================== SAVE (CREATE / UPDATE) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExpenseAdvance model)
        {
            try
            {
                ModelState.Remove("CreatedBy");
                ModelState.Remove("CreatedDate");
                ModelState.Remove("ModifiedBy");
                ModelState.Remove("ModifiedDate");

                string username = User.Identity?.Name ?? "";

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);

                int userId = user?.Id ?? 0;

                // ================= EMPLOYEE =================
                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == model.EmpId);

                if (emp == null)
                {
                    ModelState.AddModelError("", "Employee not found");
                    LoadDropdowns();
                    return View(model);
                }

                int companyId = emp.EmploymentDetails.CompanyId;
                int locationId = emp.EmploymentDetails.LocationId;
                int designationId = emp.EmploymentDetails.DesignationId ?? 0;

                // ================= GET SALARY =================
                var salary = await _context.EmployeeSalaryBreakups
                    .Where(x =>
                        x.EmployeeId == model.EmpId &&
                        x.PayrollHeadName == "Gross" &&
                        x.BreakupToDate == null)
                    .Select(x => x.Amount)
                    .FirstOrDefaultAsync();

                if (salary == 0)
                {
                    ModelState.AddModelError("", "Salary not found");
                    LoadDropdowns();
                    return View(model);
                }

                int cityCategoryId = model.CityCategory;

                // ================= POLICY HEADER =================
                var policyHeader = await _context.TravelPolicyHeader
                    .Include(x => x.Details)
                    .Where(p =>
                        p.Ref_CompanyId == companyId &&
                        p.Ref_LocationId == locationId &&
                        p.EffectiveFrom <= DateTime.Now &&
                        p.EffectiveTo >= DateTime.Now ||

                        //  DESIGNATION OPTIONAL
                        (p.DesignationId == null || p.DesignationId == designationId) &&

                      (
            (p.SalaryMaxRange == null && salary >= p.SalaryMinRange) ||
            (salary >= p.SalaryMinRange && salary < p.SalaryMaxRange)
        )
    )
    .OrderByDescending(p => p.SalaryMinRange) //  FIX
    .FirstOrDefaultAsync();

                if (policyHeader == null)
                {
                    ModelState.AddModelError("",
                        "No policy found for employee based on salary,location.");
                    LoadDropdowns();
                    return View(model);
                }

                // ================= POLICY DETAIL =================
                var policyDetail = policyHeader.Details
                    .FirstOrDefault(d => d.CityCategoryId == cityCategoryId);

                if (policyDetail == null)
                {
                    ModelState.AddModelError("",
                        "No policy found for selected city category.");
                    LoadDropdowns();
                    return View(model);
                }
                //========================Cliam date=================
                if (model.AppliedDate < DateTime.Now.Date.AddDays(-7))
                {
                    ModelState.AddModelError("AppliedDate",
                        "You cannot claim expense older than 7 days from current date");
                    LoadDropdowns();
                    return View(model);
                }
                // ================= ADVANCE VALIDATION =================
                if (model.RequestedAmount > policyDetail.AdvanceAmount)
                {
                    ModelState.AddModelError("RequestedAmount",
                        $"Max allowed advance is {policyDetail.AdvanceAmount}");
                    LoadDropdowns();
                    return View(model);
                }

                // ================= SAVE =================
                if (model.Id == 0)
                {
                    model.CreatedBy = userId;
                    model.CreatedDate = DateTime.Now;
                    model.ApprovalStatus = "Pending";
                    model.ApprovedAmount = 0;

                    model.Designation = designationId;

                    _context.ExpenseAdvance.Add(model);
                }
                else
                {
                    var existing = await _context.ExpenseAdvance
                        .FirstOrDefaultAsync(x => x.Id == model.Id);

                    if (existing == null)
                    {
                        TempData["Error"] = "Record not found";
                        return RedirectToAction("Create");
                    }

                    existing.EmpId = model.EmpId;
                    existing.Designation = designationId;
                    existing.CityCategory = model.CityCategory;
                    existing.RequestedAmount = model.RequestedAmount;
                    existing.AppliedDate = model.AppliedDate;

                    existing.ModifiedBy = userId;
                    existing.ModifiedDate = DateTime.Now;

                    _context.ExpenseAdvance.Update(existing);
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Expense Advance saved successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Create");
            }
        }

        // ===================== APPROVE / REJECT =====================
        [HttpPost]
        public async Task<IActionResult> ApproveReject([FromBody] ExpenseAdvanceApproveRequest data)
        {
            try
            {
                var record = await _context.ExpenseAdvance
                    .FirstOrDefaultAsync(x => x.Id == data.id);

                if (record == null)
                    return Json(new { success = false });

                // already rejected stop
                if (record.ApprovalStatus == "Rejected")
                {
                    return Json(new
                    {
                        success = false,
                        message = "Already rejected"
                    });
                }

                string loggedUser = User.Identity?.Name ?? "";

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == loggedUser);

                var role = await _context.Roles
                    .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == record.EmpId);

                if (emp == null)
                    return Json(new { success = false });

                var config = await _context.ApprovalConfigurations
                    .FirstOrDefaultAsync(c =>
                        c.CompanyId == emp.EmploymentDetails.CompanyId &&
                        c.LocationId == emp.EmploymentDetails.LocationId &&
                        c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                        c.ApprovalTypeId == 124 &&
                        c.IsActive);

                if (config == null)
                    return Json(new { success = false });

                var approvers = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null)
                    return Json(new { success = false });

                // role exists in matrix
                bool allowed = approvers
                    .Any(a => a.RoleID == role.RoleID);

                if (!allowed)
                {
                    return Json(new
                    {
                        success = false,
                        message = "No approval rights"
                    });
                }

                // already approved by same role
                bool alreadyApproved = await _context
                    .ExpenseAdvanceApprovalHistory
                    .AnyAsync(x =>
                        x.ExpenseAdvanceId == record.Id &&
                        x.ApproverRoleId == role.RoleID);

                if (alreadyApproved)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Already approved"
                    });
                }

                // ================= REJECT =================
                if (data.status == "Rejected")
                {
                    record.ApprovalStatus = "Rejected";

                    _context.ExpenseAdvanceApprovalHistory.Add(
                        new ExpenseAdvanceApprovalHistory
                        {
                            ExpenseAdvanceId = record.Id,
                            ApproverUserId = user.UserID,
                            ApproverRoleId = role.RoleID,
                            ApproverRoleName = role.RoleName,
                            Action = "Rejected",
                            Remarks = data.remarks,
                            ActionDate = DateTime.Now
                        });
                }
                else
                {
                    // ================= APPROVAL HISTORY =================
                    _context.ExpenseAdvanceApprovalHistory.Add(
                        new ExpenseAdvanceApprovalHistory
                        {
                            ExpenseAdvanceId = record.Id,
                            ApproverUserId = user.UserID,
                            ApproverRoleId = role.RoleID,
                            ApproverRoleName = role.RoleName,
                            Action = "Approved",
                            Remarks = data.remarks,
                            ActionDate = DateTime.Now
                        });

                    // total approvers
                    // total approvers
                    int totalApprovers =
                    approvers
                    .Select(x => x.RoleID)
                    .Distinct()
                    .Count();


                    // total approved

                    int totalApproved =
                    await _context
                    .ExpenseAdvanceApprovalHistory

                    .Where(x =>

                    x.ExpenseAdvanceId
                    ==
                    record.Id

                    &&

                    x.Action
                    ==
                    "Approved")

                    .Select(
                    x => x.ApproverRoleId)

                    .Distinct()

                    .CountAsync();

                    totalApproved += 1;


                    // ================= OVERRIDE =================

                    bool overrideRole =

                    role.RoleID

                    ==

                    config
                    .ApproverT1OverrideRoleId;


                    // override user approved

                    if (overrideRole)
                    {
                        record.ApprovalStatus
                        =
                        "Approved";

                        record.ApprovedAmount
                        =
                        record.RequestedAmount;


                        // STOP ALL PENDING FLOW

                        await _context
                        .SaveChangesAsync();


                        return Json(new
                        {
                            success = true,
                            message =
                           "Override approval completed"
                        });
                    }
                    else
                    {

                        // normal level flow

                        if (totalApproved
                        >=
                        totalApprovers)
                        {

                            record.ApprovalStatus
                            =
                            "Approved";

                            record.ApprovedAmount
                            =
                            record.RequestedAmount;

                        }
                        else
                        {

                            record.ApprovalStatus
                            =
                            "Pending";

                        }

                    }
                }

                await _context.SaveChangesAsync();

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
        //[HttpPost]
        //public async Task<IActionResult> ApproveReject([FromBody] ExpenseAdvanceApproveRequest data)
        //{
        //    try
        //    {
        //        var record = await _context.ExpenseAdvance
        //            .FirstOrDefaultAsync(x => x.Id == data.id);

        //        if (record == null)
        //            return Json(new { success = false });

        //        string loggedUser = User.Identity?.Name ?? "";

        //        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loggedUser);
        //        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

        //        var emp = await _context.Employees
        //            .Include(e => e.EmploymentDetails)
        //            .FirstOrDefaultAsync(e => e.Id == record.EmpId);

        //        var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
        //            c.CompanyId == emp.EmploymentDetails.CompanyId &&
        //            c.LocationId == emp.EmploymentDetails.LocationId &&
        //            c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
        //            c.ApprovalTypeId == 124 &&
        //            c.IsActive
        //        );

        //        var approvers = System.Text.Json.JsonSerializer
        //            .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

        //        var history = await _context.ExpenseAdvanceApprovalHistory
        //.Where(x => x.ExpenseAdvanceId == record.Id)
        //.ToListAsync();

        //        bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

        //        if (data.status == "Rejected")
        //        {
        //            record.ApprovalStatus = "Rejected";
        //        }
        //        else
        //        {
        //            if (sameLevel)
        //            {
        //                record.ApprovalStatus = "Approved";
        //            }
        //            else
        //            {
        //                var approvedLevels = history
        //                    .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
        //                    .Distinct()
        //                    .ToList();

        //                int maxLevel = approvers.Max(a => a.Level);

        //                record.ApprovalStatus =
        //                    approvedLevels.Count + 1 >= maxLevel ? "Approved" : "Pending";
        //            }

        //            //  set approved amount only when final approval
        //            if (record.ApprovalStatus == "Approved")
        //            {
        //                record.ApprovedAmount = record.RequestedAmount;
        //            }
        //        }

        //        await _context.SaveChangesAsync();

        //        return Json(new { success = true });
        //    }
        //    catch
        //    {
        //        return Json(new { success = false });
        //    }
        //}
        public async Task<IActionResult> Edit(int id)
        {
            var record = await _context.ExpenseAdvance.FindAsync(id);

            if (record == null)
                return RedirectToAction("List");

            //if (record.ApprovalStatus == "Approved")
            //{
            //    TempData["Error"] = "Approved record cannot be edited";
            //    return RedirectToAction("List");
            //}
            bool approvalStarted =

await _context
.ExpenseAdvanceApprovalHistory

.AnyAsync(x =>

x.ExpenseAdvanceId
== id);

            if (approvalStarted)
            {
                TempData["Error"] =
                "Cannot edit after approval";

                return RedirectToAction(
                "Index");
            }
            //  GET EMPLOYEE DETAILS
            var emp = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.Designation)
                .FirstOrDefaultAsync(e => e.Id == record.EmpId);

            //  SET DESIGNATION NAME
            ViewBag.DesignationName = emp?.EmploymentDetails?.Designation?.DesignationName ?? "";

            ViewBag.Employees = _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = e.EmployeeCode + " - " + e.FirstName
                }).ToList();

            return View("Create", record);
        }
        private List<SelectListItem> GetEmployeeDropdown()
        {
            string loggedUser = User.Identity?.Name ?? "";

            var user = _context.Users.FirstOrDefault(u => u.Username == loggedUser);
            var role = _context.Roles.FirstOrDefault(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            Employee emp = null;

            if (roleName != "Admin" && roleName != "Super Admin")
            {
                emp = _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefault(e => e.EmployeeCode == user.Username);
            }

            string loggedEmpCode = emp?.EmployeeCode ?? "";
            int? loggedLocationId = emp?.EmploymentDetails?.LocationId;

            List<Employee> employeesList = new();

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employeesList = _context.Employees
                    .Where(e => e.Status == "Active")
                    .ToList();
            }
            else if (roleName == "HR")
            {
                employeesList = _context.Employees
                    .Where(e =>
                        e.Status == "Active" &&
                        e.EmploymentDetails.LocationId == loggedLocationId)
                    .ToList();
            }
            else if (roleName == "Supervisor")
            {
                employeesList = _context.Employees
                    .Where(e =>
                        e.Status == "Active" &&
                        (e.EmployeeCode == loggedEmpCode ||
                         e.EmploymentDetails.ReportingManager.EmployeeCode == loggedEmpCode))
                    .ToList();
            }
            else
            {
                employeesList = _context.Employees
                    .Where(e =>
                        e.Status == "Active" &&
                        e.EmployeeCode == loggedEmpCode)
                    .ToList();
            }

            return employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = e.EmployeeCode + " - " + e.FirstName + " " + e.LastName
                }).ToList();
        }
        private void LoadDropdowns()
        {
            ViewBag.Employees = GetEmployeeDropdown();
        }

        private class ApproverRoleLevel
        {
            public int RoleID { get; set; }
            public int Level { get; set; }
        }
    }

    public class ExpenseAdvanceApproveRequest
    {
        public int id { get; set; }
        public string status { get; set; }
        public string remarks { get; set; }
    }
}