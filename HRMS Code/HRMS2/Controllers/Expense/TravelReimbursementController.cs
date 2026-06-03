
using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class TravelReimbursementController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly ApprovalAccessService _access;
        public TravelReimbursementController(
     HRMSDbContext context,
     ApprovalAccessService access)
        {
            _context = context;
            _access = access;
        }
        public async Task<IActionResult> List()
        {
            int loggedUserId =
            _context.Users
            .Where(x =>
                x.Username ==
                User.Identity.Name)
            .Select(x => x.UserID)
            .FirstOrDefault();

            var user =
            await _context.Users
            .FirstOrDefaultAsync(
            x => x.UserID ==
            loggedUserId);

            int loggedRoleId =
            user.RoleId;

            var loggedEmployee =
            await _context.Employees
            .Include(x =>
                x.EmploymentDetails)
            .FirstOrDefaultAsync(
            x => x.EmployeeCode ==
            user.Username);

            int loggedEmpId =
            loggedEmployee?.Id ?? 0;

            var allRecords =
            await _context
            .TravelReimbursement

            .Include(x =>
                x.Employee)

            .ThenInclude(x =>
                x.EmploymentDetails)

            .ToListAsync();

            List<TravelReimbursement>
            records = new();

            foreach (var rec in allRecords)
            {
                bool ownEntry =
                rec.EmployeeId
                ==
                loggedEmpId;

                bool canView =
                await _access
                .CanViewEmployee(

                    124, // travel approval type

                    loggedUserId,

                    loggedRoleId,

                    rec.EmployeeId
                );

                if (!ownEntry && !canView)
                    continue;

                rec.CanApprove =
                await _access
                .CanApprove(

                    124,

                    rec.Id,

                    loggedRoleId,

                    rec.EmployeeId
                );

                if (ownEntry)
                    rec.CanApprove = false;

                records.Add(rec);
            }

            var employees =
            await _context.Employees

            .Include(x =>
                x.EmploymentDetails)

            .ThenInclude(x =>
                x.Designation)

            .ToListAsync();

            foreach (var rec in records)
            {
                rec.Employee =
                employees
                .FirstOrDefault(
                x => x.Id ==
                rec.EmployeeId);
            }

            return PartialView(
            "_ReimbursementList",
            records);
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

        //    List<TravelReimbursement> records = new();

        //    // ================= ROLE BASED FILTER =================
        //    if (roleName == "Admin" || roleName == "Super Admin")
        //    {
        //        records = await _context.TravelReimbursement.ToListAsync();
        //    }
        //    else if (roleName == "HR")
        //    {
        //        records = await _context.TravelReimbursement
        //            .Where(r => _context.Employees.Any(e =>
        //                e.Id == r.EmployeeId &&
        //                e.EmploymentDetails.LocationId == user.Locationid))
        //            .ToListAsync();
        //    }
        //    else
        //    {
        //        records = await _context.TravelReimbursement
        //            .Where(r =>
        //                r.EmployeeId == loggedUserId ||
        //                _context.Employees.Any(e =>
        //                    e.Id == r.EmployeeId &&
        //                    e.EmploymentDetails.ReportingManager.Id == loggedUserId))
        //            .ToListAsync();
        //    }

        //    // ================= NAME MAPPING =================
        //    var employees = await _context.Employees
        //        .Include(e => e.EmploymentDetails)
        //        .ThenInclude(ed => ed.Designation)
        //        .ToListAsync();

        //    foreach (var rec in records)
        //    {
        //        var emp = employees.FirstOrDefault(e => e.Id == rec.EmployeeId);

        //        if (emp != null)
        //        {
        //            rec.Employee = emp;
        //        }
        //    }

        //    // ================= APPROVAL MATRIX =================
        //    foreach (var rec in records)
        //    {
        //        rec.CanApprove = false;

        //        if (rec.EmployeeId == loggedUserId)
        //            continue;

        //        // 👉 add this column in model if not exists
        //        // public string ApprovalStatus { get; set; }

        //        if (rec.ApprovalStatus != "Pending")
        //            continue;

        //        var emp = await _context.Employees
        //            .Include(e => e.EmploymentDetails)
        //            .FirstOrDefaultAsync(e => e.Id == rec.EmployeeId);

        //        if (emp?.EmploymentDetails == null)
        //            continue;

        //        var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
        //            c.CompanyId == emp.EmploymentDetails.CompanyId &&
        //            c.LocationId == emp.EmploymentDetails.LocationId &&
        //            c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
        //            c.ApprovalTypeId == 124 &&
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

        //        // 👉 create this table like ExpenseAdvanceApprovalHistory
        //        var history = await _context.TravelReimbursementApprovalHistory
        //            .Where(h => h.TravelReimbursementId == rec.Id)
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

        //    return PartialView("_ReimbursementList", records);
        //}
        [HttpGet]
        public IActionResult Create(int? id)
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

            // ================= ROLE BASED EMPLOYEE LIST =================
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
                        e.EmploymentDetails.LocationId == loggedLocationId &&
                        e.Status == "Active")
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
                // Employee
                employeesList = _context.Employees
                    .Where(e => e.EmployeeCode == loggedEmpCode && e.Status == "Active")
                    .ToList();
            }

            // ================= DROPDOWN =================
            ViewBag.EmployeeList = employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = e.EmployeeCode + " - " + e.FirstName + " " + e.LastName
                }).ToList();

            ViewBag.SelectedEmployee = emp?.Id;

            if (id == null)
            {
                return View(new TravelReimbursement());
            }

            var data = _context.TravelReimbursement.FirstOrDefault(x => x.Id == id);

            return View(data);
        }

        [HttpPost]
        public IActionResult Create(TravelReimbursement model)
        {
            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefault(e => e.Id == model.EmployeeId);

            if (emp == null)
            {
                ModelState.AddModelError("", "Employee not found");
                return View(model);
            }

            model.DesignationId = emp.EmploymentDetails.DesignationId;
            // ================= GET SALARY =================
            var salary = _context.EmployeeSalaryBreakups
                .Where(x =>
                    x.EmployeeId == model.EmployeeId &&
                    x.PayrollHeadName == "Gross" &&
                    x.BreakupToDate == null)
                .Select(x => x.Amount)
                .FirstOrDefault();

            // ================= POLICY HEADER =================
            var policyHeader = _context.TravelPolicyHeader
     .Include(x => x.Details)
     .Where(p =>
         p.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
         p.Ref_LocationId == emp.EmploymentDetails.LocationId &&

         // ✅ DATE
         p.EffectiveFrom <= model.FromDate &&
         (
             p.EffectiveTo == null ||
             p.EffectiveTo == DateTime.MinValue ||
             p.EffectiveTo >= model.ToDate
         ) &&

         // ✅ DESIGNATION (FIXED)
         (
             p.DesignationId == null ||
             p.DesignationId == model.DesignationId
         ) &&

         // ✅ SALARY (FIXED)
         (
             salary >= (p.SalaryMinRange ?? 0) &&
             (
                 p.SalaryMaxRange == null ||
                 p.SalaryMaxRange == 0 ||
                 salary <= p.SalaryMaxRange
             )
         )
     )
     .OrderByDescending(p => p.SalaryMinRange)
     .FirstOrDefault();
            // ================= POLICY DETAIL =================
            var policy = policyHeader?.Details
      ?.FirstOrDefault(d => d.CityCategoryId == model.CityCategoryId);

            // ================= VALIDATION =================
            if (policyHeader == null || policy == null)
            {
                ModelState.AddModelError("",
                    "No policy found based on salary and city category.");
                return View(model);
            }

            // ================= FILE UPLOAD =================
            string filePath = null;

            if (model.UploadFile != null)
            {
                string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string fileName = Guid.NewGuid() + Path.GetExtension(model.UploadFile.FileName);
                string fullPath = Path.Combine(folderPath, fileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    model.UploadFile.CopyTo(stream);
                }

                filePath = "/uploads/" + fileName;
            }

            // ================= DAYS =================
            int days = (model.ToDate - model.FromDate).Days + 1;
            //==================claim=================
            if (model.FromDate < DateTime.Now.Date.AddDays(-7))
            {
                ModelState.AddModelError("FromDate",
                    "You cannot claim expense older than 7 days from current date");
            }

            // ================= VALIDATIONS =================
            if (model.BreakfastTotalAmount > (policy.BreakfastMax ?? 0) * days)
                ModelState.AddModelError("BreakfastTotalAmount", "Exceeded breakfast limit");

            if (model.LunchTotalAmount > (policy.LunchMax ?? 0) * days)
                ModelState.AddModelError("LunchTotalAmount", "Exceeded lunch limit");

            if (model.DinnerTotalAmount > (policy.DinnerMax ?? 0) * days)
                ModelState.AddModelError("DinnerTotalAmount", "Exceeded dinner limit");

            if (model.Lodging > (policy.StayMax ?? 0) * days)
                ModelState.AddModelError("Lodging", "Exceeded stay limit");

            decimal localAmount = 0;

            if (!string.IsNullOrEmpty(model.VehicleType))
            {
                decimal rate = model.VehicleType == "2W"
                    ? policy.TwoWheelerRate ?? 0
                    : policy.FourWheelerRate ?? 0;

                // localAmount = (model.TravelKM ?? 0) * 2 * rate;
                localAmount =
 (model.TravelKM ?? 0)
 * rate;
            }

            model.TravelTotalAmountLocal = localAmount;

            if (model.TravelType == "Train" && !policy.IsTrainAllowed)
                ModelState.AddModelError("TravelType", "Train not allowed");

            if (model.TravelType == "Flight" && !policy.IsFlightAllowed)
                ModelState.AddModelError("TravelType", "Flight not allowed");

            if (model.TravelType == "Bus" && !policy.IsBusAllowed)
                ModelState.AddModelError("TravelType", "Bus not allowed");

            //if (model.TravelTotalAmount > (policy.TravelMax ?? 0))
            //    ModelState.AddModelError("TravelTotalAmount", "Exceeded travel limit");

            if (!ModelState.IsValid)
            {
                ViewBag.EmployeeList = GetEmployeeDropdown();
                ViewBag.SelectedEmployee = model.EmployeeId;

                return View(model);
            }

            // ================= TOTAL =================
            model.Total =
                model.BreakfastTotalAmount +
                model.LunchTotalAmount +
                model.DinnerTotalAmount +
                model.Lodging +
                model.TravelTotalAmount +
                model.TravelTotalAmountLocal;

            // ================= ADVANCE =================
            var advance = _context.ExpenseAdvance
                .Where(a =>
                    a.EmpId == model.EmployeeId &&
                    a.CityCategory == model.CityCategoryId &&
                    a.ApprovalStatus == "Approved" &&
                    a.AppliedDate <= model.FromDate
                )
                .OrderByDescending(a => a.AppliedDate)
                .FirstOrDefault();

            decimal adv = advance != null
                ? ((advance.ApprovedAmount ?? 0) > 0
                    ? (advance.ApprovedAmount ?? 0)
                    : advance.RequestedAmount)
                : 0;

            model.AdvancePaid = adv;
            model.BalanceAmount = model.Total - adv;

            // ================= UPSERT =================
            if (model.Id == 0)
            {
                // INSERT
                model.ApplyDate = DateTime.Now;

                if (filePath != null)
                    model.FileUpload = filePath;

                _context.TravelReimbursement.Add(model);
            }
            else
            {
                // UPDATE
                var existing = _context.TravelReimbursement.FirstOrDefault(x => x.Id == model.Id);

                if (existing == null)
                    return NotFound();

                existing.EmployeeId = model.EmployeeId;
                existing.DesignationId = model.DesignationId;
                existing.CityCategoryId = model.CityCategoryId;
                existing.FromDate = model.FromDate;
                existing.ToDate = model.ToDate;
                existing.BreakfastTotalAmount = model.BreakfastTotalAmount;
                existing.LunchTotalAmount = model.LunchTotalAmount;
                existing.DinnerTotalAmount = model.DinnerTotalAmount;
                existing.Lodging = model.Lodging;
                existing.TravelTotalAmount = model.TravelTotalAmount;
                existing.VehicleType = model.VehicleType;
                existing.TravelType = model.TravelType;
                existing.TravelKM = model.TravelKM;
                existing.TravelTotalAmountLocal = model.TravelTotalAmountLocal;
                existing.AdvancePaid = model.AdvancePaid;
                existing.BalanceAmount = model.BalanceAmount;
                existing.Total = model.Total;
                existing.Remarks = model.Remarks;

                if (filePath != null)
                    existing.FileUpload = filePath;

                _context.TravelReimbursement.Update(existing);
            }

            _context.SaveChanges();
            return RedirectToAction("Index", "ExpenseAdvance", new { tab = "reimbursement" });
            //return RedirectToAction("Index");
        }

        [HttpGet]
        public JsonResult GetAdvance(int empId, int cityCategoryId, DateTime fromDate)
        {
            var advance = _context.ExpenseAdvance
                .Where(a =>
                    a.EmpId == empId &&
                    a.CityCategory == cityCategoryId &&
                    a.ApprovalStatus == "Approved" &&
                    a.AppliedDate <= fromDate
                )
                .OrderByDescending(a => a.AppliedDate)
                .FirstOrDefault();

            decimal adv = advance != null
      ? ((advance.ApprovedAmount ?? 0) > 0
          ? (advance.ApprovedAmount ?? 0)
          : advance.RequestedAmount)
      : 0;

            return Json(adv);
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

        [HttpGet]

        public JsonResult GetTravelRate(int empId, int cityCategoryId, DateTime fromDate, DateTime toDate)
        {
            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefault(e => e.Id == empId);

            if (emp == null) return Json(null);

            var salary = _context.EmployeeSalaryBreakups
     .Where(x =>
         x.EmployeeId == emp.Id &&
         x.PayrollHeadName == "Gross" &&
         x.BreakupToDate == null)
     .Select(x => x.Amount)
     .FirstOrDefault();

            var policyHeader = _context.TravelPolicyHeader
       .Include(x => x.Details)
       .Where(p =>
           p.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
           p.Ref_LocationId == emp.EmploymentDetails.LocationId &&

           // ✅ FIX DATE CONDITION
           p.EffectiveFrom <= fromDate &&
           (
               p.EffectiveTo == null ||
               p.EffectiveTo == DateTime.MinValue ||
               p.EffectiveTo >= toDate
           ) &&

           // ✅ FIX DESIGNATION
           (
               p.DesignationId == null ||
               p.DesignationId == emp.EmploymentDetails.DesignationId
           ) &&

           // ✅ FIX SALARY
           (
               salary >= (p.SalaryMinRange ?? 0) &&
               (
                   p.SalaryMaxRange == null ||
                   p.SalaryMaxRange == 0 ||
                   salary <= p.SalaryMaxRange
               )
           )
       )
       .OrderByDescending(p => p.SalaryMinRange)
       .FirstOrDefault();
            var policy = policyHeader?.Details
                .FirstOrDefault(d => d.CityCategoryId == cityCategoryId);

            if (policy == null) return Json(null);

            return Json(new
            {
                twoW = policy.TwoWheelerRate ?? 0,
                fourW = policy.FourWheelerRate ?? 0,
                isTrain = policy.IsTrainAllowed,
                isFlight = policy.IsFlightAllowed,
                isBus = policy.IsBusAllowed,
                travelMax = policy.TravelMax ?? 0
            });
        }
        [HttpPost]
        public async Task<IActionResult>
ApproveReject(
[FromBody]
ReimbursementApproveRequest data)
        {
            try
            {
                var record =
                await _context
                .TravelReimbursement
                .FirstOrDefaultAsync(
                    x => x.Id == data.id);

                if (record == null)
                    return Json(
                    new { success = false });

                // stop after reject
                if (record.ApprovalStatus == "Rejected")
                {
                    return Json(new
                    {
                        success = false,
                        message = "Already rejected"
                    });
                }

                string loggedUser =
                User.Identity?.Name ?? "";

                var user =
                await _context.Users
                .FirstOrDefaultAsync(
                x => x.Username ==
                loggedUser);

                var role =
                await _context.Roles
                .FirstOrDefaultAsync(
                x => x.RoleID ==
                user.RoleId);

                var emp =
                await _context.Employees
                .Include(x => x.EmploymentDetails)
                .FirstOrDefaultAsync(
                x => x.Id ==
                record.EmployeeId);

                var config =
                await _context
                .ApprovalConfigurations
                .FirstOrDefaultAsync(c =>

                    c.CompanyId ==
                    emp.EmploymentDetails.CompanyId

                    &&

                    c.LocationId ==
                    emp.EmploymentDetails.LocationId

                    &&

                    c.EmployeeCategoryT1 ==
                    emp.EmploymentDetails.EmployeeCategoryId

                    &&

                    c.ApprovalTypeId == 124

                    &&

                    c.IsActive
                );

                if (config == null)
                    return Json(
                    new { success = false });

                var approvers =
                System.Text.Json
                .JsonSerializer
                .Deserialize<
                List<ApproverRoleLevel>>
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
                await _context
                .TravelReimbursementApprovalHistory
                .AnyAsync(x =>

                x.TravelReimbursementId
                ==
                record.Id

                &&

                x.ApproverRoleId
                ==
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

                // ===== REJECT =====

                if (data.status == "Rejected")
                {
                    record.ApprovalStatus =
                    "Rejected";

                    _context
                    .TravelReimbursementApprovalHistory
                    .Add(
                    new TravelReimbursementApprovalHistory
                    {
                        TravelReimbursementId =
                        record.Id,

                        ApproverRoleId =
                        role.RoleID,

                        ApprovedBy =
                        user.UserID,

                        Status =
                        "Rejected",

                        Remarks =
                        data.remarks,

                        ApprovedDate =
                        DateTime.Now
                    });
                }

                else
                {
                    _context
                    .TravelReimbursementApprovalHistory
                    .Add(
                    new TravelReimbursementApprovalHistory
                    {
                        TravelReimbursementId =
                        record.Id,

                        ApproverRoleId =
                        role.RoleID,

                        ApprovedBy =
                        user.UserID,

                        Status =
                        "Approved",

                        Remarks =
                        data.remarks,

                        ApprovedDate =
                        DateTime.Now
                    });

                    int totalApprovers =
                    approvers
                    .Select(x => x.RoleID)
                    .Distinct()
                    .Count();

                    int totalApproved =
                    await _context
                    .TravelReimbursementApprovalHistory

                    .Where(x =>

                    x.TravelReimbursementId
                    ==
                    record.Id

                    &&

                    x.Status
                    ==
                    "Approved")

                    .Select(
                    x => x.ApproverRoleId)

                    .Distinct()

                    .CountAsync();

                    totalApproved += 1;

                    // ===== OVERRIDE =====

                    bool overrideRole =

                    role.RoleID

                    ==

                    config
                    .ApproverT1OverrideRoleId;

                    if (overrideRole)
                    {
                        record.ApprovalStatus =
                        "Approved";

                        await _context
                        .SaveChangesAsync();

                        return Json(new
                        {
                            success = true,
                            message =
                            "Override approval"
                        });
                    }

                    else
                    {
                        if (totalApproved
                        >=
                        totalApprovers)
                        {
                            record.ApprovalStatus =
                            "Approved";
                        }
                        else
                        {
                            record.ApprovalStatus =
                            "Pending";
                        }
                    }
                }

                await _context
                .SaveChangesAsync();

                return Json(
                new { success = true });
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
        //public async Task<IActionResult> ApproveReject([FromBody] ReimbursementApproveRequest data)
        //{
        //    try
        //    {
        //        var record = await _context.TravelReimbursement
        //            .FirstOrDefaultAsync(x => x.Id == data.id);

        //        if (record == null)
        //            return Json(new { success = false });

        //        string loggedUser = User.Identity?.Name ?? "";

        //        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loggedUser);
        //        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

        //        var emp = await _context.Employees
        //            .Include(e => e.EmploymentDetails)
        //            .FirstOrDefaultAsync(e => e.Id == record.EmployeeId);

        //        var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
        //            c.CompanyId == emp.EmploymentDetails.CompanyId &&
        //            c.LocationId == emp.EmploymentDetails.LocationId &&
        //            c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
        //            c.ApprovalTypeId == 124 && // reimbursement
        //            c.IsActive
        //        );

        //        var approvers = System.Text.Json.JsonSerializer
        //            .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

        //        // ================= SAVE HISTORY =================
        //        var historyEntry = new TravelReimbursementApprovalHistory
        //        {
        //            TravelReimbursementId = record.Id,
        //            ApproverRoleId = role.RoleID,
        //            ApprovedBy = user.Id,
        //            Status = data.status,
        //            Remarks = data.remarks,
        //            ApprovedDate = DateTime.Now
        //        };

        //        _context.TravelReimbursementApprovalHistory.Add(historyEntry);

        //        var history = await _context.TravelReimbursementApprovalHistory
        //            .Where(x => x.TravelReimbursementId == record.Id)
        //            .ToListAsync();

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
        //                    approvedLevels.Count >= maxLevel ? "Approved" : "Pending";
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

            // ✅ SAME LOGIC AS CREATE PAGE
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
                // Employee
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
                    Text = e.EmployeeCode + " - " + e.FirstName
                }).ToList();
        }
    }
}
public class ReimbursementApproveRequest
{
    public int id { get; set; }
    public string status { get; set; }
    public string remarks { get; set; }
}