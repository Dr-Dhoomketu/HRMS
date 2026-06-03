using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class EmployeeLoanController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccess;

        public EmployeeLoanController(HRMSDbContext context, UserAccessHelper userAccess)
        {
            _context = context;
            _userAccess = userAccess;
        }

        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]

        public async Task<IActionResult> List()

        {
            string loggedUser = User.Identity?.Name ?? "";

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loggedUser);
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            int loggedUserId = user.UserID;
            int loggedRoleId = user.RoleId;
            string roleName = role?.RoleName ?? "";

            List<EmployeeLoanApplication> loans = new();

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                loans = await _context.EmployeeLoanApplications.ToListAsync();
            }
            else if (roleName == "HR")
            {
                loans = await _context.EmployeeLoanApplications
                    .Where(l => _context.Employees.Any(e =>
                        e.Id == l.EmployeeId &&
                        e.EmploymentDetails.LocationId == user.Locationid))
                    .ToListAsync();
            }
            else
            {
                loans = await _context.EmployeeLoanApplications
                    .Where(l =>
                        l.EmployeeId == loggedUserId ||
                        _context.Employees.Any(e =>
                            e.EmploymentDetails.ReportingManager.Id == loggedUserId &&
                            e.Id == l.EmployeeId))
                    .ToListAsync();
            }
            //  Get employee names
            var employeeDict = await _context.Employees
                .ToDictionaryAsync(e => e.Id, e => e.FirstName + " " + e.LastName);

            //  Get loan type names
            var loanTypeDict = await _context.LookupDetails
                .ToDictionaryAsync(l => l.Id, l => l.DetailName);

            //  Map names
            foreach (var loan in loans)
            {
                loan.EmployeeName = employeeDict.ContainsKey(loan.EmployeeId)
                    ? employeeDict[loan.EmployeeId]
                    : "";

                loan.LoanTypeName = loanTypeDict.ContainsKey(loan.LoanTypeId)
                    ? loanTypeDict[loan.LoanTypeId]
                    : "";
            }
            // APPLY APPROVAL MATRIX (SAME AS LEAVE)
            foreach (var loan in loans)
            {
                loan.CanApprove = false;

                if (loan.EmployeeId == loggedUserId)
                    continue;

                if (loan.Status != "Pending")
                    continue;

                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.ReportingManager)
                    .FirstOrDefaultAsync(e => e.Id == loan.EmployeeId);

                if (emp?.EmploymentDetails == null)
                    continue;

                var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId ==126 &&
                    c.IsActive
                );

                if (config == null) continue;

                var approvers = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null) continue;

                var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);
                if (myRole == null) continue;

                var history = await _context.LoanApprovalHistories
    .Where(h =>
        h.LoanId == loan.Id &&
        h.ApprovalType == "Loan")
    .ToListAsync();

                bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

                if (sameLevel)
                {
                    if (!history.Any())
                        loan.CanApprove = true;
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
                        loan.CanApprove = true;

                    continue;
                }

                int highestApproved = approvedLevels.Max();

                int nextLevel = approvers
                    .Where(a => a.Level > highestApproved)
                    .Select(a => a.Level)
                    .OrderBy(x => x)
                    .FirstOrDefault();

                if (myRole.Level == nextLevel)
                    loan.CanApprove = true;
            }

            var skipRequests = await _context.LoanEMISkipRequests
    .Where(x => x.Status == "Pending")
    .ToListAsync();

            foreach (var skip in skipRequests)
            {
                skip.CanApprove = false;

                var loan = loans.FirstOrDefault(l => l.Id == skip.LoanId);
                if (loan == null) continue;

                if (loan.EmployeeId == loggedUserId)
                    continue;

                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.ReportingManager)
                    .FirstOrDefaultAsync(e => e.Id == loan.EmployeeId);

                if (emp?.EmploymentDetails == null)
                    continue;

                var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId ==126 &&
                    c.IsActive
                );

                if (config == null) continue;

                var approvers = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null) continue;

                var myRole = approvers.FirstOrDefault(a => a.RoleID == loggedRoleId);
                if (myRole == null) continue;

                // ✅ FIXED HISTORY
                var history = await _context.LoanApprovalHistories
                    .Where(h =>
                        h.SkipRequestId == skip.Id &&
                        h.ApprovalType == "SkipEMI")
                    .ToListAsync();

                bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

                if (sameLevel)
                {
                    if (!history.Any())
                        skip.CanApprove = true;

                    continue;
                }

                var approvedLevels = history
                    .Where(h => approvers.Any(a => a.RoleID == h.ApproverRoleId))
                    .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
                    .Distinct()
                    .ToList();

                int lowestLevel = approvers.Min(a => a.Level);

                if (!approvedLevels.Any())
                {
                    if (myRole.Level == lowestLevel)
                        skip.CanApprove = true;

                    continue;
                }

                int highestApproved = approvedLevels.Max();

                int nextLevel = approvers
                    .Where(a => a.Level > highestApproved)
                    .Select(a => a.Level)
                    .OrderBy(x => x)
                    .FirstOrDefault();

                if (myRole.Level == nextLevel)
                    skip.CanApprove = true;
            }
            ViewBag.SkipRequests = skipRequests;

            return View(loans);
        }

        [HttpPost]
        public async Task<IActionResult> ApproveRejectLoan([FromBody] ApproveRequest data)
        {
            var loan = await _context.EmployeeLoanApplications.FindAsync(data.id);
            if (loan == null)
                return Json(new { success = false });

            // Status
            loan.Status = data.status == "Rejected" ? "Rejected" : "Approved";
            loan.ApproverRemarks = data.remarks;
            loan.ApprovalDate = DateTime.Now;

            // STORE EMI START DATE
            if (data.emiStartDate.HasValue)
            {
                loan.EMIStartDate = data.emiStartDate;
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == User.Identity.Name);

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            _context.LoanApprovalHistories.Add(new LoanApprovalHistory
            {
                LoanId = loan.Id,
                ApproverUserId = user.UserID,
                ApproverRoleId = user.RoleId,
                ApproverRoleName = role?.RoleName,
                Action = data.status,
                Remarks = data.remarks,
                ActionDate = DateTime.Now,
                ApprovalType = "Loan"
            });

            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
        [HttpPost]

        public async Task<IActionResult> ApproveRejectSkip([FromBody] SkipApprove data)
        {
            var skip = await _context.LoanEMISkipRequests.FindAsync(data.Id);
            if (skip == null)
                return Json(new { success = false });

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == User.Identity.Name);

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            // Save history
            _context.LoanApprovalHistories.Add(new LoanApprovalHistory
            {
                LoanId = skip.LoanId,
                SkipRequestId = skip.Id,   // ✅ IMPORTANT
                ApproverUserId = user.UserID,
                ApproverRoleId = user.RoleId,
                ApproverRoleName = role?.RoleName,
                Action = data.Status,
                Remarks = data.Remarks,
                ActionDate = DateTime.Now,
                ApprovalType = "SkipEMI"
            });

            skip.Status = data.Status;
            skip.ApprovalDate = DateTime.Now;

            //  DO NOT TOUCH EMIStartDate

            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
        public class SkipApprove
        {
            public int Id { get; set; }
            public string Status { get; set; }
            public string Remarks { get; set; }
            public DateTime? NextEMIDate { get; set; }
        }
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await BindDropdowns();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(EmployeeLoanApplication model)
        {
            ModelState.Remove("Id");

            if (!ModelState.IsValid)
            {
                await BindDropdowns();
                return View(model);
            }

            // ================= EMPLOYEE DETAILS =================
            var emp = await _context.EmploymentDetails
                .FirstOrDefaultAsync(x => x.EmployeeId == model.EmployeeId);

            if (emp == null)
            {
                ModelState.AddModelError("", "Employee details not found");
                await BindDropdowns();
                return View(model);
            }

            // ================= POLICY =================
            var policy = await _context.LoanPolicySetup
                .FirstOrDefaultAsync(p =>
                    p.CompanyId == emp.CompanyId &&
                    p.LocationId == emp.LocationId &&
                    p.CategoryId == emp.EmployeeCategoryId &&
                    p.LoanTypeId == model.LoanTypeId &&
                    p.IsActive);

            if (policy == null)
            {
                ModelState.AddModelError("", "No loan policy found");
                await BindDropdowns();
                return View(model);
            }

            // ================= VALIDATION =================
            if (model.RequestedAmount > policy.MaximumLoanAmount)
            {
                ModelState.AddModelError("RequestedAmount",
                    $"Max allowed: {policy.MaximumLoanAmount}");
            }

            // =========================================================
            //  (A) BLOCK IF PREVIOUS LOAN NOT PAID
            // =========================================================

            var activeLoans = await _context.EmployeeLoanApplications
                .Where(l =>
                    l.EmployeeId == model.EmployeeId &&
                    l.Status == "Approved" &&
                    l.EMIStartDate != null)
                .ToListAsync();

            foreach (var loan in activeLoans)
            {
                DateTime emiDate = loan.EMIStartDate.Value;
                int tenure = loan.RequestedTenureMonths ?? 0;

                bool fullyPaid = true;

                var loanTypeName = await _context.LookupDetails
                    .Where(x => x.Id == loan.LoanTypeId)
                    .Select(x => x.DetailName)
                    .FirstOrDefaultAsync();

                for (int i = 0; i < tenure; i++)
                {
                    var payroll = await _context.PayrollMonthly_Agro
                        .FirstOrDefaultAsync(p =>
                            p.EmployeeId == loan.EmployeeId &&
                            p.Month == emiDate.Month &&
                            p.Year == emiDate.Year);

                    if (payroll == null)
                    {
                        fullyPaid = false;
                        break;
                    }

                    bool paid = await _context.PayrollMonthlyDetails_Agro
                        .AnyAsync(d =>
                            d.PayrollId == payroll.PayrollId &&
                            d.HeadName.ToLower() == loanTypeName.ToLower() &&
                            d.HeadType.ToLower().Contains("deduct"));

                    if (!paid)
                    {
                        fullyPaid = false;
                        break;
                    }

                    emiDate = emiDate.AddMonths(1);
                }

                if (!fullyPaid)
                {
                    ModelState.AddModelError("", "Previous loan is not fully paid.");
                    await BindDropdowns();
                    return View(model);
                }
            }

            // =========================================================
            // 🟡 (B) APPLY ONLY AFTER TENURE COMPLETION
            // =========================================================

            var lastLoan = await _context.EmployeeLoanApplications
                .Where(l =>
                    l.EmployeeId == model.EmployeeId &&
                    l.Status == "Approved")
                .OrderByDescending(l => l.ApprovalDate)
                .FirstOrDefaultAsync();

            if (lastLoan != null && lastLoan.EMIStartDate != null)
            {
                int tenure = lastLoan.RequestedTenureMonths ?? 0;

                DateTime endDate = lastLoan.EMIStartDate.Value.AddMonths(tenure);

                if (DateTime.Now < endDate)
                {
                    ModelState.AddModelError("",
                        $"You can apply after {endDate:dd-MMM-yyyy}");
                    await BindDropdowns();
                    return View(model);
                }
            }

            // =========================================================
            // AUTO CALCULATION
            // =========================================================

            decimal amount = model.RequestedAmount;
            decimal emi = model.EMIAmount;
            int tenureInput = model.RequestedTenureMonths ?? 0;

            if (amount > 0 && emi > 0 && tenureInput == 0)
                model.RequestedTenureMonths = (int)Math.Ceiling(amount / emi);

            else if (amount > 0 && tenureInput > 0 && emi == 0)
                model.EMIAmount = amount / tenureInput;

            else if (emi > 0 && tenureInput > 0 && amount == 0)
                model.RequestedAmount = emi * tenureInput;

            // =========================================================
            // SAVE DATA
            // =========================================================

            if (model.Id == 0)
            {
                model.Status = "Pending";
                model.CreatedDate = DateTime.Now;
                model.InterestRate = policy.DefaultInterestRate ?? 0;

                _context.EmployeeLoanApplications.Add(model);
            }
            else
            {
                var existing = await _context.EmployeeLoanApplications
                    .FirstOrDefaultAsync(x => x.Id == model.Id);

                if (existing == null)
                    return NotFound();

                existing.EmployeeId = model.EmployeeId;
                existing.LoanTypeId = model.LoanTypeId;
                existing.RequestedAmount = model.RequestedAmount;
                existing.EMIAmount = model.EMIAmount;
                existing.RequestedTenureMonths = model.RequestedTenureMonths;
                existing.InterestRate = policy.DefaultInterestRate ?? 0;
                existing.ModifyDate = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("List");
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var loan = await _context.EmployeeLoanApplications
                .FirstOrDefaultAsync(x => x.Id == id);

            if (loan == null)
                return NotFound();

            await BindDropdowns();

            return View("Create", loan);
        }



        [HttpGet]
        public async Task<JsonResult> CheckLoanPolicy(int employeeId, int loanTypeId, decimal amount)
        {
            var emp = await _context.EmploymentDetails
                .FirstOrDefaultAsync(x => x.EmployeeId == employeeId);

            if (emp == null)
                return Json(new { success = false, message = "Employee not found" });

            var policy = await _context.LoanPolicySetup
                .FirstOrDefaultAsync(p =>
                    p.CompanyId == emp.CompanyId &&
                    p.LocationId == emp.LocationId &&
                    p.CategoryId == emp.EmployeeCategoryId &&
                    p.LoanTypeId == loanTypeId &&
                    p.IsActive);

            if (policy == null)
                return Json(new { success = false, message = "Policy not found" });

            if (amount > policy.MaximumLoanAmount)
                return Json(new { success = false, message = $"Max allowed: {policy.MaximumLoanAmount}" });

            return Json(new { success = true });
        }
        private async Task BindDropdowns()
        {
            string loggedUser = User.Identity?.Name ?? "";

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loggedUser);
            if (user == null) return;

            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            Employee emp = null;

            if (roleName != "Admin" && roleName != "Super Admin")
            {
                emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.EmployeeCode == user.Username);
            }

            string loggedEmpCode = emp?.EmployeeCode ?? "";
            int? loggedLocationId = emp?.EmploymentDetails?.LocationId;

            List<Employee> employeesList = new();

            // ✅ SAME LOGIC AS LEAVE APPLY
            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employeesList = await _context.Employees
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
                        .Where(e =>
                            globalLocIds.Contains(e.EmploymentDetails.LocationId) &&
                            e.Status == "Active")
                        .ToListAsync();
                }
                else
                {
                    employeesList = await _context.Employees
                        .Where(e =>
                            e.EmploymentDetails.LocationId == loggedLocationId &&
                            e.Status == "Active")
                        .ToListAsync();
                }
            }
            else if (roleName == "Supervisor")
            {
                employeesList = await _context.Employees
                    .Where(e =>
                        e.Status == "Active" &&
                        (e.EmployeeCode == loggedEmpCode ||
                         e.EmploymentDetails.ReportingManager.EmployeeCode == loggedEmpCode))
                    .ToListAsync();
            }
            else
            {
                // Employee → only himself
                employeesList = await _context.Employees
                    .Where(e => e.EmployeeCode == loggedEmpCode && e.Status == "Active")
                    .ToListAsync();
            }

            // ✅ SAME FORMAT AS LEAVE APPLY
            ViewBag.Employees = employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = $"{e.EmployeeCode} - {e.GetFullName()}"
                })
                .ToList();

            // ✅ Auto select logged employee
            ViewBag.SelectedEmployee = emp?.Id;

            // Loan Types (keep your existing)
            var loanLookupId = await _context.Lookups
                .Where(x => x.LookupCode == "LKP0032" && x.Status)
                .Select(x => x.id)
                .FirstOrDefaultAsync();

            ViewBag.LoanTypes = await _context.LookupDetails
                .Where(x => x.RefLookupId == loanLookupId && x.Status)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.DetailName
                }).ToListAsync();
        }

        public class ApproveRequest
        {
            public int id { get; set; }
            public string status { get; set; }
            public string remarks { get; set; }
            public DateTime? emiStartDate { get; set; }
        }

        public async Task<IActionResult> Roster(int id)
        {
            var loan = await _context.EmployeeLoanApplications
                .FirstOrDefaultAsync(x => x.Id == id);

            if (loan == null || loan.EMIStartDate == null)
                return NotFound();

            List<LoanEMIRoster> roster = new();

            decimal balance = loan.RequestedAmount;
            decimal emi = loan.EMIAmount;

            int tenure = loan.RequestedTenureMonths ?? 0;

            DateTime emiDate = loan.EMIStartDate.Value;

            var loanTypeName = await _context.LookupDetails
                .Where(x => x.Id == loan.LoanTypeId)
                .Select(x => x.DetailName)
                .FirstOrDefaultAsync();

            for (int monthNo = 1; monthNo <= tenure; monthNo++)
            {
                int month = emiDate.Month;
                int year = emiDate.Year;

                decimal principal = 0;
                decimal interest = 0;

                string status = "Pending";

                // CHECK SKIP REQUEST
                var skipRequest = await _context.LoanEMISkipRequests
                    .FirstOrDefaultAsync(s =>
                        s.LoanId == loan.Id &&
                        s.SkipMonth == month &&
                        s.SkipYear == year);

                // ================= SKIPPED =================
                if (skipRequest != null)
                {
                    if (skipRequest.Status == "Pending")
                    {
                        status = "Skip Requested";
                    }
                    else if (skipRequest.Status == "Approved")
                    {
                        status = "Skipped";
                    }
                }

                // ================= PAID CHECK =================
                if (status != "Skipped")
                {
                    var payroll = await _context.PayrollMonthly_Agro
                        .FirstOrDefaultAsync(p =>
                            p.EmployeeId == loan.EmployeeId &&
                            p.Month == month &&
                            p.Year == year);

                    if (payroll != null)
                    {
                        var deductions = await _context.PayrollMonthlyDetails_Agro
                            .Where(d => d.PayrollId == payroll.PayrollId)
                            .ToListAsync();

                        bool deducted = deductions.Any(d =>
                            !string.IsNullOrEmpty(d.HeadName) &&
                            !string.IsNullOrEmpty(d.HeadType) &&
                            d.HeadType.ToLower().Contains("deduct") &&
                            d.HeadName.Replace(" ", "").ToLower()
                                .Contains(loanTypeName.Replace(" ", "").ToLower())
                        );

                        if (deducted)
                        {
                            status = "Paid";
                        }
                    }

                    principal = emi;

                    balance -= emi;

                    if (balance < 0)
                        balance = 0;
                }

                roster.Add(new LoanEMIRoster
                {
                    MonthNo = monthNo,
                    EMIStartDate = emiDate,
                    Status = status,
                    EMI = Math.Round(emi, 0),
                    Principal = Math.Round(principal, 0),
                    Interest = Math.Round(interest, 0),
                    Balance = Math.Round(balance, 0)
                });

                emiDate = emiDate.AddMonths(1);
            }

            ViewBag.EmployeeId = loan.EmployeeId;

            return View(roster);
        }
        //   public async Task<IActionResult> Roster(int id)
        //   {
        //       var loan = await _context.EmployeeLoanApplications
        //           .FirstOrDefaultAsync(x => x.Id == id);

        //       if (loan == null || loan.EMIStartDate == null)
        //           return NotFound();

        //       List<LoanEMIRoster> roster = new();

        //       decimal balance = loan.RequestedAmount;
        //       decimal emi = loan.EMIAmount;
        //       int remainingEmi = loan.RequestedTenureMonths ?? 0;

        //       DateTime emiDate = loan.EMIStartDate.Value;

        //       var approvedSkips = await _context.LoanEMISkipRequests
        //           .Where(s => s.LoanId == loan.Id && s.Status == "Approved")
        //           .ToListAsync();

        //       var loanTypeName = await _context.LookupDetails
        //           .Where(x => x.Id == loan.LoanTypeId)
        //           .Select(x => x.DetailName)
        //           .FirstOrDefaultAsync();

        //       int monthNo = 1;

        //       while (remainingEmi > 0)
        //       {
        //           int month = emiDate.Month;
        //           int year = emiDate.Year;

        //           bool isSkipped = approvedSkips.Any(s =>
        //               s.SkipMonth == month && s.SkipYear == year);

        //           string status = "Pending";

        //           decimal principal = 0;
        //           decimal interest = 0;

        //           if (isSkipped)
        //           {
        //               status = "Skipped";

        //               // Extend tenure (do NOT reduce EMI)
        //               //  remainingEmi++;
        //           }
        //           else
        //           {
        //               var payroll = await _context.PayrollMonthly_Agro
        //                   .FirstOrDefaultAsync(p =>
        //                       p.EmployeeId == loan.EmployeeId &&
        //                       p.Month == month &&
        //                       p.Year == year);

        //               if (payroll != null)
        //               {
        //                   var deductions = await _context.PayrollMonthlyDetails_Agro
        //.Where(d => d.PayrollId == payroll.PayrollId)
        //.ToListAsync();

        //                   bool deducted = deductions.Any(d =>
        //                       !string.IsNullOrEmpty(d.HeadName) &&
        //                       !string.IsNullOrEmpty(d.HeadType) &&
        //                       d.HeadType.ToLower().Contains("deduct") &&
        //                       d.HeadName.Replace(" ", "").ToLower()
        //                           .Contains(loanTypeName.Replace(" ", "").ToLower())
        //                   );

        //                   if (deducted)
        //                   {
        //                       status = "Paid";
        //                   }
        //               }

        //               // EMI logic
        //               principal = emi;
        //               balance -= emi;

        //               remainingEmi--;
        //           }

        //           roster.Add(new LoanEMIRoster
        //           {
        //               MonthNo = monthNo,
        //               EMIStartDate = emiDate,
        //               Status = status,
        //               EMI = emi,
        //               Principal = principal,
        //               Interest = interest,
        //               Balance = balance < 0 ? 0 : balance
        //           });

        //           emiDate = emiDate.AddMonths(1);
        //           monthNo++;
        //       }

        //       ViewBag.EmployeeId = loan.EmployeeId;

        //       return View(roster);
        //   }
        [HttpPost]
        public async Task<IActionResult> RequestSkipEMI([FromBody] SkipRequest model)
        {
            if (model == null)
                return Json(new { success = false });

            var loan = await _context.EmployeeLoanApplications
                .FirstOrDefaultAsync(x => x.Id == model.LoanId);

            if (loan == null)
                return Json(new { success = false });

            bool alreadyExists = await _context.LoanEMISkipRequests
                .AnyAsync(x =>
                    x.LoanId == model.LoanId &&
                    x.SkipMonth == model.Month &&
                    x.SkipYear == model.Year &&
                    x.Status == "Pending");

            if (alreadyExists)
                return Json(new { success = false, message = "Already requested" });

            _context.LoanEMISkipRequests.Add(new LoanEMISkipRequest
            {
                LoanId = model.LoanId,
                EmployeeId = loan.EmployeeId,
                SkipMonth = model.Month,
                SkipYear = model.Year,
                Reason = model.Reason,
                Status = "Pending"
            });

            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
        public class SkipRequest
        {
            public int LoanId { get; set; }
            public int EmployeeId { get; set; }
            public int Month { get; set; }
            public int Year { get; set; }
            public string Reason { get; set; }
        }
    }
}
