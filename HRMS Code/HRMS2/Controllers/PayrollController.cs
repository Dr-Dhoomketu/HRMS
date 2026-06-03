using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace HRMS2.Controllers
{
    [Authorize]
    public class PayrollController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly UserAccessHelper _userAccessHelper;
        private readonly PermissionHelper _permissionHelper;
        private readonly IDropdownService _dps;
        private readonly AttendanceStatusService _attendanceService;
        private readonly IMemoryCache _cache;

        public PayrollController(HRMSDbContext db, UserAccessHelper userAccessHelper, PermissionHelper permissionHelper, IDropdownService dps, AttendanceStatusService attendanceService, IMemoryCache cache)
        {
            _db = db;
            _userAccessHelper = userAccessHelper;
            _permissionHelper = permissionHelper;
            _dps = dps;
            _attendanceService = attendanceService;
            _cache = cache;
        }

        #region Index
        public async Task<IActionResult> Index()
        {
            var pageId = await _db.Pages.Where(p => p.PageName == "Monthly Payroll").Select(p => p.PageID).FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found");

            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

            if (canNoAccess)
                return RedirectToAction("AccessDenied", "Login");

            if (canFullAccess)
                canView = canAdd = canEdit = canDelete = true;

            if (!canView)
                return RedirectToAction("AccessDenied", "Login");

            ViewBag.CanView = canView;
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;

            ViewBag.Companies = await _dps.GetCompanySelectList();

            var model = new PayrollCalculationViewModel
            {
                Month = DateTime.Today.Month,
                Year = DateTime.Today.Year
            };

            await LoadDropdowns(model);

            return View(model);
        }
        #endregion
        #region Calculate Pay Days
        [HttpPost]
        public async Task<IActionResult> CalculatePayDays(PayrollCalculationViewModel model)
        {
            string cacheKey = $"PAYROLL_ATTENDANCE_{model.CompanyId}_{model.LocationId}_{model.Month}_{model.Year}";
            if (!_cache.TryGetValue(cacheKey, out List<PayrollEmployeeRow> data))
            {
                data = new List<PayrollEmployeeRow>();
                if (model.CompanyId == 0 || model.LocationId == 0)
                    return BadRequest("Company and Location are required.");

                DateTime start = new DateTime(model.Year, model.Month, 1);
                DateTime end = start.AddMonths(1).AddDays(-1);

                var employees = await _db.Employees
                    .Where(e => e.EmploymentDetails != null && (e.EmploymentDetails.LastWorkingDate == null || e.EmploymentDetails.LastWorkingDate >= DateOnly.FromDateTime(start)))
                    .Where(e =>
                        e.EmploymentDetails!.CompanyId == model.CompanyId
                        && e.EmploymentDetails.LocationId == model.LocationId)
                    .Select(e => new
                    {
                        e.Id,
                        e.EmployeeCode,
                        EmployeeName = e.GetFullName(),
                        Designation = e.EmploymentDetails!.Designation.DesignationName
                    })
                    .ToListAsync();

                var empIds = employees.Select(e => e.Id).ToList();

                var allAttendance = await _db.Attendance
                    .Where(a => empIds.Contains(a.EmployeeId)
                             && a.ADate >= start && a.ADate <= end)
                    .ToListAsync();

                var attendanceLookup = allAttendance
                    .GroupBy(a => a.EmployeeId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var lateComingPenalty = await _db.Penalties
                    .Where(p => p.PenaltyType == "LateComing" && p.PenaltyDate >= start && p.PenaltyDate <= end && p.PenaltyAmount > 0)
                    .ToDictionaryAsync(p => p.EmployeeId, p => p.PenaltyAmount);

                // Apply sandwich
                allAttendance = _attendanceService.ApplySandwichPolicy(allAttendance);

                foreach (var emp in employees)
                {
                    double P = 0, A = 0, WO = 0, HLD = 0;
                    double L = 0, OD = 0;
                    double penaltyTotal = 0;
                    int penaltyDays = 0;

                    bool sandwichApplied = false;

                    attendanceLookup.TryGetValue(emp.Id, out var attendance);
                    attendance ??= new List<Attendance>();

                    foreach (var att in attendance)
                    {
                        var status = att.Status;

                        if (att.SandwichApplied == true)
                            sandwichApplied = true;

                        if (att.PenaltyApplied == true)
                        {
                            penaltyDays++;

                            if (att.Penalty.HasValue)
                                penaltyTotal += att.Penalty.Value;
                        }

                        switch (status)
                        {
                            // PRESENT
                            case "P":
                            case "POH":
                            case "POW":
                                P += 1;
                                break;

                            // HALF PRESENT + HALF ABSENT
                            case "HLF":
                                P += 0.5;
                                A += 0.5;
                                break;

                            // ABSENT
                            case "A":
                                A += 1;
                                break;

                            // WEEKOFF / HOLIDAY
                            case "WO":
                                WO += 1;
                                break;

                            // HOLIDAY
                            case "HLD":
                                HLD += 1;
                                break;

                            // LEAVE
                            case "L":
                                L += 1;
                                break;

                            // POL = ONLY PRESENT
                            case "POL":
                                P += 1;
                                break;

                            // HALF LEAVE + PRESENT
                            case "HL-P":
                                P += 0.5;
                                L += 0.5;
                                break;

                            // HALF LEAVE + ABSENT
                            case "HL-A":
                                A += 0.5;
                                L += 0.5;
                                break;

                            // OD FULL
                            case "OD":
                                OD += 1;
                                break;

                            // OD HALF + PRESENT
                            case "OD-P":
                                P += 0.5;
                                OD += 0.5;
                                break;

                            // OD HALF + ABSENT
                            case "OD-A":
                                A += 0.5;
                                OD += 0.5;
                                break;
                            case "HL-OD":
                                L += 0.5;
                                OD += 0.5;
                                break;
                        }
                    }

                    // FINAL PAYDAYS
                    double totalPayDays = P + WO + HLD + L + OD;

                    double latePenalty = lateComingPenalty.ContainsKey(emp.Id) ? (double)lateComingPenalty[emp.Id]! : 0.0;
                    if (latePenalty > 0)
                    {
                        totalPayDays -= latePenalty;
                        penaltyTotal += latePenalty;
                    }

                    data.Add(new PayrollEmployeeRow
                    {
                        EmployeeId = emp.Id,
                        EmployeeCode = emp.EmployeeCode,
                        EmployeeName = emp.EmployeeName,
                        Designation = emp.Designation,

                        PresentDays = P,
                        AbsentDays = A,
                        Holidays = HLD,
                        WeekOffs = WO,
                        LeaveDays = L,
                        ODDays = OD,

                        PenaltyDaysCount = penaltyDays,
                        LateComingPenalty = latePenalty,
                        TotalPenalty = penaltyTotal,

                        SandwichPolicyApplied = sandwichApplied,
                        TotalPayDays = Math.Round(totalPayDays, 2)
                    });
                }

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
                    SlidingExpiration = TimeSpan.FromMinutes(5)
                };

                _cache.Set(cacheKey, data, GetCacheOptions());
                string salaryCacheKey = $"PAYROLL_SALARY_{model.CompanyId}_{model.LocationId}_{model.Month}_{model.Year}";
                _cache.Remove(salaryCacheKey);
            }

            return Json(data);
        }
        #endregion
        #region Calculate Salary
        [HttpPost]
        public async Task<IActionResult> CalculateSalary(PayrollCalculationViewModel model)
        {
            string attendanceCacheKey = $"PAYROLL_ATTENDANCE_{model.CompanyId}_{model.LocationId}_{model.Month}_{model.Year}";
            string salaryCacheKey = $"PAYROLL_SALARY_{model.CompanyId}_{model.LocationId}_{model.Month}_{model.Year}";
            if (_cache.TryGetValue(salaryCacheKey, out List<PayrollEmployeeSalaryRow> cachedSalary))
            {
                return Json(cachedSalary);
            }
            if (!_cache.TryGetValue(attendanceCacheKey, out List<PayrollEmployeeRow> employees))
            {
                return BadRequest("Attendance expired. Please recalculate.");
            }
            int monthDays = DateTime.DaysInMonth(model.Year, model.Month);
            var salaryRows = new List<PayrollEmployeeSalaryRow>();

            var empIds = employees.Select(e => e.EmployeeId).ToList();

            var allSalaryHeads = await _db.EmployeeSalaryBreakups
                .Where(x => empIds.Contains(x.EmployeeId) && x.IsVisible && x.BreakupToDate == null)
                .ToListAsync();

            var allDeductions = await _db.PayrollEmployeeDeductions
                .Where(d => empIds.Contains(d.EmployeeId)
                         && d.CompanyId == model.CompanyId
                         && (d.LocationId == model.LocationId || d.LocationId == 0)
                         && d.Month == model.Month
                         && d.Year == model.Year
                         && d.Amount > 0)
                .ToListAsync();

            foreach (var emp in employees)
            {
                decimal totalPayDays = (decimal)emp.TotalPayDays;

                var row = new PayrollEmployeeSalaryRow
                {
                    EmployeeId = emp.EmployeeId,
                    EmployeeCode = emp.EmployeeCode,
                    EmployeeName = emp.EmployeeName
                };

                decimal totalEarning = 0;
                decimal totalDeduction = 0;

                var salaryHeads = allSalaryHeads.Where(x => x.EmployeeId == emp.EmployeeId);

                foreach (var h in salaryHeads)
                {
                    if (h.HeadType == "CTC_Calculation") continue;

                    decimal amount =
                        Math.Round((h.Amount / monthDays) * totalPayDays, 2);

                    if (h.HeadType == "Earning" && h.Name != "Gross")
                    {
                        row.Earnings[h.Name] = amount;
                        totalEarning += amount;
                    }
                    else if (h.HeadType == "Deduction")
                    {
                        row.Deductions[h.Name] = amount;
                        totalDeduction += amount;
                    }
                    else
                    {
                        continue;
                    }
                }

                var uploadedDeductions = allDeductions.Where(x => x.EmployeeId == emp.EmployeeId);

                foreach (var d in uploadedDeductions)
                {
                    if (row.Deductions.ContainsKey(d.HeadName))
                        row.Deductions[d.HeadName] += d.Amount;
                    else
                        row.Deductions[d.HeadName] = d.Amount;

                    totalDeduction += d.Amount;
                }

                row.TotalEarnings = totalEarning;
                row.TotalDeductions = totalDeduction;
                row.NetPay = totalEarning - totalDeduction;

                salaryRows.Add(row);
            }
            _cache.Set(attendanceCacheKey, employees, GetCacheOptions());
            _cache.Set(salaryCacheKey, salaryRows, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
                SlidingExpiration = TimeSpan.FromMinutes(5)
            });
            return Json(salaryRows);
        }

        #endregion
        #region Save Payroll
        [HttpPost]
        public async Task<IActionResult> SavePayroll(PayrollCalculationViewModel model)
        {
            if (model.CompanyId == 0 || model.LocationId == 0)
                return BadRequest("Company and Location are required.");

            string attendanceCacheKey = $"PAYROLL_ATTENDANCE_{model.CompanyId}_{model.LocationId}_{model.Month}_{model.Year}";
            string salaryCacheKey = $"PAYROLL_SALARY_{model.CompanyId}_{model.LocationId}_{model.Month}_{model.Year}";

            if (!_cache.TryGetValue(attendanceCacheKey, out List<PayrollEmployeeRow> attendance))
                return BadRequest("Attendance data expired. Please recalculate.");

            if (!_cache.TryGetValue(salaryCacheKey, out List<PayrollEmployeeSalaryRow> salary))
                return BadRequest("Salary data expired. Please calculate salary.");

            using var transaction = await _db.Database.BeginTransactionAsync();

            try
            {
                var empIds = attendance.Select(x => x.EmployeeId).ToList();

                // STEP 1: Remove existing payroll (overwrite logic)
                var existingPayrolls = await _db.PayrollMonthly
                    .Where(x =>
                        x.CompanyId == model.CompanyId &&
                        x.LocationId == model.LocationId &&
                        x.Month == model.Month &&
                        x.Year == model.Year &&
                        empIds.Contains(x.EmployeeId))
                    .ToListAsync();

                if (existingPayrolls.Any())
                {
                    var existingIds = existingPayrolls.Select(x => x.Id).ToList();

                    var existingDetails = await _db.PayrollSalaryDetails
                        .Where(x => existingIds.Contains(x.PayrollMonthlyId))
                        .ToListAsync();

                    _db.PayrollSalaryDetails.RemoveRange(existingDetails);
                    _db.PayrollMonthly.RemoveRange(existingPayrolls);

                    await _db.SaveChangesAsync(); // flush delete first
                }

                // STEP 2: Prepare inserts
                var payrollMonthlies = new List<PayrollMonthly>();
                var payrollDetails = new List<PayrollSalaryDetail>();

                foreach (var att in attendance)
                {
                    var sal = salary.FirstOrDefault(x => x.EmployeeId == att.EmployeeId);
                    if (sal == null) continue;

                    var monthly = new PayrollMonthly
                    {
                        EmployeeId = att.EmployeeId,
                        EmployeeCode = att.EmployeeCode,

                        CompanyId = model.CompanyId,
                        LocationId = model.LocationId,
                        EmployeeCategory = model.EmployeeCategory,

                        Month = model.Month,
                        Year = model.Year,

                        PresentDays = (decimal)att.PresentDays,
                        AbsentDays = (decimal)att.AbsentDays,
                        Holidays = (decimal)att.Holidays,
                        WeekOffs = (decimal)att.WeekOffs,
                        LeaveDays = (decimal)att.LeaveDays,
                        ODDays = (decimal)att.ODDays,

                        PenaltyDaysCount = att.PenaltyDaysCount,
                        LateComingPenalty = (decimal)att.LateComingPenalty,
                        TotalPenalty = (decimal)att.TotalPenalty,
                        SandwichApplied = att.SandwichPolicyApplied,

                        TotalPayDays = (decimal)att.TotalPayDays,

                        TotalEarnings = sal.TotalEarnings,
                        TotalDeductions = sal.TotalDeductions,
                        NetPay = sal.NetPay,

                        CreatedDate = DateTime.Now
                    };

                    payrollMonthlies.Add(monthly);

                    // Earnings
                    foreach (var e in sal.Earnings)
                    {
                        payrollDetails.Add(new PayrollSalaryDetail
                        {
                            PayrollMonthly = monthly,
                            EmployeeId = att.EmployeeId,
                            Month = model.Month,
                            Year = model.Year,
                            HeadName = e.Key,
                            HeadType = "Earning",
                            Amount = e.Value
                        });
                    }

                    // Deductions
                    foreach (var d in sal.Deductions)
                    {
                        payrollDetails.Add(new PayrollSalaryDetail
                        {
                            PayrollMonthly = monthly,
                            EmployeeId = att.EmployeeId,
                            Month = model.Month,
                            Year = model.Year,
                            HeadName = d.Key,
                            HeadType = "Deduction",
                            Amount = d.Value
                        });
                    }
                }

                // STEP 3: Bulk insert (single save)
                await _db.PayrollMonthly.AddRangeAsync(payrollMonthlies);
                await _db.PayrollSalaryDetails.AddRangeAsync(payrollDetails);

                await _db.SaveChangesAsync();

                await transaction.CommitAsync();

                _cache.Remove(attendanceCacheKey);
                _cache.Remove(salaryCacheKey);

                return Ok(new
                {
                    message = "Payroll saved successfully",
                    count = payrollMonthlies.Count
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
        }
        #endregion


        //private decimal CalculateGratuity(Employee emp, decimal yearlyBasic)
        //{
        //    if (!emp.EmploymentDetails.DateOfJoining.HasValue)
        //        return 0;

        //    DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        //    int years = today.Year - emp.EmploymentDetails.DateOfJoining.Value.Year;

        //    if (emp.EmploymentDetails.DateOfJoining > today.AddYears(-years))
        //        years--;

        //    if (years < 5)
        //        return 0;

        //    return Math.Round(years * (yearlyBasic / 2), 2);
        //}

        #region Helper Methods

        private async Task LoadDropdowns(PayrollCalculationViewModel model)
        {
            ViewBag.Companies = await _dps.GetCompanySelectList();
            if (model.CompanyId != 0)
            {
                ViewBag.Locations = await _dps.GetLocationSelectList(model.CompanyId);
            }
            if (model.LocationId != 0)
            {
                ViewBag.Categories = await _dps.GetCategorySelectList(model.LocationId, "Employee");
            }
        }

        private MemoryCacheEntryOptions GetCacheOptions()
        {
            return new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
                SlidingExpiration = TimeSpan.FromMinutes(5)
            };
        }

        #endregion

    }

}
