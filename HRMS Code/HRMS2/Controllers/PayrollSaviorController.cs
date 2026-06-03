using System.Text.Json;
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace HRMS2.Controllers
{
    [Authorize]
    public class PayrollSaviorController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly UserAccessHelper _userAccessHelper;
        private readonly PermissionHelper _permissionHelper;


        public PayrollSaviorController(HRMSDbContext db, UserAccessHelper userAccessHelper, PermissionHelper permissionHelper)
        {
            _db = db;
            _userAccessHelper = userAccessHelper;
            _permissionHelper = permissionHelper;
        }

        public async Task<IActionResult> Index()
        {

            var pageId = await _db.Pages
        .Where(p => p.PageName == "Payroll Calculation")
        .Select(p => p.PageID)
        .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found");

            // Permissions
            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

            // 🚫 No Access
            if (canNoAccess)
                return RedirectToAction("AccessDenied", "Login");

            // ✅ Full Access
            if (canFullAccess)
                canView = canAdd = canEdit = canDelete = true;

            // ❌ If no view permission
            if (!canView)
                return RedirectToAction("AccessDenied", "Login");

            // Pass to UI
            ViewBag.CanView = canView;
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            var model = new PayrollCalculationViewModel_Agro
            {
                Month = DateTime.Today.Month,
                Year = DateTime.Today.Year
            };

            await LoadDropdowns(model);

            return View(model);
        }
        double GetWorkedHours(DateTime inTime, DateTime outTime)
        {
            return (outTime - inTime).TotalHours;
        }



        public enum DayType
        {
            PresentFull,      // 1.0
            PresentHalf,      // 0.5
            ODFull,           // 1.0
            ODHalf,           // 0.5
            LeaveFull,        // 1.0
            LeaveHalf,        // 0.5
            Holiday,          // 1.0
            WeekOff,          // 1.0
            Absent,           // 0
            PenaltyFull,      // 0
            PenaltyHalf       // 0.5
        }
        private async Task<Dictionary<DateTime, DayResult>> BuildUnifiedCalendar(
         int empId,
         DateTime start,
         DateTime end,
         int companyId,
         int locationId)
        {
            try
            {
                var cal = new Dictionary<DateTime, DayResult>();

                // ================= FETCH DATA =================

                var attendance = await _db.Attendance
      .Where(a => a.EmployeeId == empId &&
                  a.ADate >= start &&
                  a.ADate <= end)
      .GroupBy(a => a.ADate.Date)
      .ToDictionaryAsync(g => g.Key, g => g.First());

                var ods = await _db.OnDuties
                    .Where(o => o.EmployeeId == empId &&
                                o.Status == "Approved" &&
                                o.FromDate <= end &&
                                o.ToDate >= start)
                    .ToListAsync();

                var leaves = await _db.LeaveApply
                    .Where(l => l.EmployeeID == empId &&
                                l.ApprovalStatus == "Approved" &&
                                l.StartDate <= end &&
                                l.EndDate >= start)
                    .ToListAsync();

                var gpos = await _db.GatePass
                    .Where(g => g.EmployeeId == empId &&
                                g.Status == "Approved" &&
                                g.GatePassDate >= start &&
                                g.GatePassDate <= end)
                    .Select(g => g.GatePassDate.Value.Date)
                    .ToHashSetAsync();

                var holidayRanges = await _db.HolidayMasters
                    .Where(h => h.Ref_CompanyId == companyId &&
                                h.Ref_LocationId == locationId &&
                                h.HolidayFromDate <= end &&
                                h.HolidayToDate >= start)
                    .Select(h => new { h.HolidayFromDate, h.HolidayToDate })
                    .ToListAsync();

                var holidays = holidayRanges
                    .SelectMany(h =>
                        Enumerable.Range(0, (h.HolidayToDate.Date - h.HolidayFromDate.Date).Days + 1)
                            .Select(d => h.HolidayFromDate.Date.AddDays(d)))
                    .ToHashSet();

                var penalty = await _db.Penalties
                    .Where(p => p.EmployeeId == empId &&
                                p.PenaltyDate >= start &&
                                p.PenaltyDate <= end)
                    .GroupBy(a => a.PenaltyDate.Date)
                    .ToDictionaryAsync(g => g.Key, g => g.First());

                //var weekOffs = await (
                //    from es in _db.EmployeeShifts
                //    join sm in _db.ShiftMasters on es.ShiftId equals sm.ShiftId
                //    where es.EmployeeId == empId &&
                //          (sm.ShiftName == "OFF" || sm.ShiftName == "WO")
                //    select es.ShiftDate.Date
                //).ToHashSetAsync();
                // ================= SHIFT WEEKOFF =================
                var shiftWeekOffs = await (
                    from es in _db.EmployeeShifts
                    join sm in _db.ShiftMasters on es.ShiftId equals sm.ShiftId
                    where es.EmployeeId == empId &&
                          (sm.ShiftName == "OFF" || sm.ShiftName == "WO")
                    select es.ShiftDate.Date
                ).ToHashSetAsync();


                // ================= WEEKOFF MASTER =================
                var weeklyOff = await _db.WeekOff
                    .Where(w =>
                        w.CompanyId == companyId &&
                        w.LocationId == locationId &&

                        w.Fromdate <= end &&
                        w.Todate >= start)
                    .FirstOrDefaultAsync();


                // ================= CONVERT DAYS =================
                DayOfWeek? day1 = null;
                DayOfWeek? day2 = null;

                if (weeklyOff != null)
                {
                    if (!string.IsNullOrEmpty(weeklyOff.WeekOffDay1))
                        day1 = Enum.Parse<DayOfWeek>(weeklyOff.WeekOffDay1, true);

                    if (!string.IsNullOrEmpty(weeklyOff.WeekOffDay2))
                        day2 = Enum.Parse<DayOfWeek>(weeklyOff.WeekOffDay2, true);
                }


                // ================= FINAL COMBINED WEEKOFF =================
                var weekOffs = new HashSet<DateTime>(shiftWeekOffs);

                // 👉 Only add master weekoff IF shift not defined for that day
                if (weeklyOff != null)
                {
                    for (var d = start.Date; d <= end.Date; d = d.AddDays(1))
                    {
                        // Skip if already shift-based weekoff (priority)
                        if (weekOffs.Contains(d))
                            continue;

                        if ((day1 != null && d.DayOfWeek == day1) ||
                            (day2 != null && d.DayOfWeek == day2))
                        {
                            weekOffs.Add(d);
                        }
                    }
                }
                // ================= DAY LOOP =================

                for (var d = start.Date; d <= end.Date; d = d.AddDays(1))
                {
                    cal[d] = new DayResult();

                    attendance.TryGetValue(d, out var att);
                    bool hasAttendance = att?.InTime != null && att?.OutTime != null;
                    penalty.TryGetValue(d, out var pent);
                    double workedHrs = 0;
                    if (hasAttendance)
                    {
                        var inDt = d.Date + att.InTime.Value.ToTimeSpan();
                        var outDt = d.Date + att.OutTime.Value.ToTimeSpan();

                        if (outDt <= inDt)
                            outDt = outDt.AddDays(1);

                        workedHrs = (outDt - inDt).TotalHours;

                    }

                    // ================= 1️⃣ GPO =================
                    if (gpos.Contains(d))
                    {
                        if (pent != null && pent.AttendanceType == "FullDay")
                        {
                            cal[d].Absent = 1;
                        }
                        else if (pent != null && pent.AttendanceType == "HalfDay")
                        {
                            cal[d].Present = 0.5m;
                            cal[d].Absent = 0.5m;
                        }
                        else
                        {
                            cal[d].Present = 1;
                        }
                        continue;
                    }



                    // ================= 7️⃣ HOLIDAY =================
                    if (holidays.Contains(d))
                    {
                        if (pent != null && pent.AttendanceType == "FullDay")
                        {
                            cal[d].Absent = 1;
                        }
                        else if (pent != null && pent.AttendanceType == "HalfDay")
                        {
                            cal[d].Holiday = 0.5m;
                            cal[d].Absent = 0.5m;
                        }
                        else
                        {
                            cal[d].Holiday = 1;
                        }
                        continue;
                    }

                    // ================= 3️⃣ FULL OD =================
                    var od = ods.FirstOrDefault(o => o.FromDate.Date <= d && o.ToDate.Date >= d);
                    var lv = leaves.FirstOrDefault(l => l.StartDate.Date <= d && l.EndDate.Date >= d);
                    if (od != null && od.FullDay == 1)
                    {
                        if (pent != null && pent.AttendanceType == "FullDay")
                        {
                            cal[d].Absent = 1;
                        }
                        else if (pent != null && pent.AttendanceType == "HalfDay")
                        {
                            cal[d].OD = 0.5m;
                            cal[d].Absent = 0.5m;
                        }
                        else
                        {
                            cal[d].OD = 1;
                        }
                        continue;
                    }
                    // ================= 2️⃣ HALF OD + ATTENDANCE MERGE =================
                    if (od != null && od.HalfDay == 1)
                    {
                        if (pent != null && pent.AttendanceType == "FullDay")
                        {
                            cal[d].Absent = 1;
                        }
                        else if (pent != null && pent.AttendanceType == "HalfDay")
                        {
                            if (hasAttendance && workedHrs >= 4)
                            {
                                cal[d].OD = 0.5m;
                            }
                            else
                            {
                                cal[d].OD = 0;
                            }
                            cal[d].Absent = 0.5m;
                        }
                        else
                        {
                            cal[d].OD = 0.5m;
                            if (hasAttendance && workedHrs >= 4)
                            {
                                cal[d].Present = 0.5m;
                            }
                            else if (lv != null && lv.DayType == "Half")
                            {
                                cal[d].Leave = 0.5m;
                            }
                            else
                            {
                                cal[d].Absent = 0.5m;
                            }
                        }
                        continue;
                    }
                    // ================= 5️⃣ FULL LEAVE =================
                    if (lv != null && lv.DayType == "Full")
                    {
                        if (pent != null && pent.AttendanceType == "FullDay")
                        {
                            cal[d].Absent = 1;
                        }
                        else if (pent != null && pent.AttendanceType == "HalfDay")
                        {
                            cal[d].Leave = 0.5m;
                            cal[d].Absent = 0.5m;
                        }
                        else
                        {
                            cal[d].Leave = 1;
                        }
                        continue;
                    }

                    // ================= 4️⃣ HALF LEAVE + ATTENDANCE MERGE =================
                    if (lv != null && lv.DayType == "HalfDay")
                    {
                        if (pent != null && pent.AttendanceType == "FullDay")
                        {
                            cal[d].Absent = 1;
                        }
                        else if (pent != null && pent.AttendanceType == "HalfDay")
                        {
                            if (hasAttendance && workedHrs >= 4)
                            {
                                cal[d].Leave = 0.5m;
                            }
                            else
                            {
                                cal[d].Leave = 0;
                            }
                            cal[d].Absent = 0.5m;
                        }
                        else
                        {
                            cal[d].Leave = 0.5m;
                            if (hasAttendance && workedHrs >= 4)
                            {
                                cal[d].Present = 0.5m;
                            }
                            else
                            {
                                cal[d].Absent = 0.5m;
                            }
                        }

                        continue;
                    }
                    // ================= 8️⃣ WEEKOFF =================
                    if (weekOffs.Contains(d))
                    {
                        if (pent != null && pent.AttendanceType == "FullDay")
                        {
                            cal[d].Absent = 1;
                        }
                        else if (pent != null && pent.AttendanceType == "HalfDay")
                        {
                            cal[d].Absent = 0.5m;
                            if (hasAttendance && workedHrs >= 4)
                            {
                                cal[d].Present = 0.5m;
                            }
                            else
                            {
                                cal[d].WeekOff = 0.5m;
                            }
                        }
                        else
                        {
                            if (hasAttendance && workedHrs >= 4)
                            {
                                cal[d].Present = 1;
                            }
                            else
                            {
                                cal[d].WeekOff = 1;
                            }
                        }
                        continue;
                    }
                    // ================= 6️⃣ ATTENDANCE =================
                    if (hasAttendance)
                    {
                        if (pent != null && pent.AttendanceType == "FullDay")
                        {
                            cal[d].Absent = 1;
                            continue;
                        }
                        if (workedHrs >= 6)
                        {
                            if (pent != null && pent.AttendanceType == "HalfDay")
                            {
                                cal[d].Present = 0.5m;
                                cal[d].Absent = 0.5m;
                            }
                            else
                            {
                                cal[d].Present = 1;
                            }
                        }
                        else if (workedHrs >= 4)
                        {
                            if (pent != null && pent.AttendanceType == "HalfDay")
                            {
                                cal[d].Absent = 1;
                            }
                            else
                            {
                                cal[d].Present = 0.5m;
                                cal[d].Absent = 0.5m;
                            }
                        }
                        else
                        {
                            cal[d].Absent = 1;
                        }
                    }
                    else
                        cal[d].Absent = 1;
                    continue;
                }
                return cal;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        private async Task<int> ApplySandwich(Dictionary<DateTime, DayResult> cal, int empCode, DateTime end)
        {
            var days = cal.Keys.OrderBy(d => d).ToList();
            int sandwichAbsent = 0;

            bool IsLossDay(DayResult d) => d.Absent > 0;
            bool IsSandwichCandidate(DayResult d) =>
                d.WeekOff > 0 || d.Holiday > 0;

            int i = 0;

            while (i < days.Count)
            {
                // Skip non-holiday/weekoff
                if (!IsSandwichCandidate(cal[days[i]]))
                {
                    i++;
                    continue;
                }

                // Start of continuous block
                int start = i;
                int endIdx = i;

                while (endIdx + 1 < days.Count &&
                       IsSandwichCandidate(cal[days[endIdx + 1]]))
                {
                    endIdx++;
                }

                int leftIdx = start - 1;
                int rightIdx = endIdx + 1;

                bool leftAbsent = leftIdx >= 0 && IsLossDay(cal[days[leftIdx]]);
                bool rightAbsent =
                    rightIdx < days.Count
                        ? IsLossDay(cal[days[rightIdx]])
                        : await IsNextDayAbsentAsync(empCode, days[endIdx]);

                if (leftAbsent && rightAbsent)
                {
                    // Convert entire block to Absent
                    for (int k = start; k <= endIdx; k++)
                    {
                        cal[days[k]].Holiday = 0;
                        cal[days[k]].WeekOff = 0;
                        cal[days[k]].Absent = 1;
                        sandwichAbsent++;
                    }
                }

                i = endIdx + 1;
            }

            return sandwichAbsent;
        }

        [HttpPost]
        public async Task<IActionResult> CalculatePayrollUnified(PayrollCalculationViewModel_Agro model)
        {
            DateTime start = new DateTime(model.Year, model.Month, 1);
            DateTime end = start.AddMonths(1).AddDays(-1);

            _db.TempAttendanceCalculation.RemoveRange(
                _db.TempAttendanceCalculation.Where(x =>
                    x.Month == model.Month &&
                    x.Year == model.Year &&
                    x.Ref_CompanyId == model.Ref_CompanyId &&
                    x.Ref_LocationId == model.Ref_LocationId));

            await _db.SaveChangesAsync();
            //var employees = await _db.EmploymentDetails
            //    .Include(e => e.Employee)
            //    .Where(e => e.LastWorkingDate == null || e.LastWorkingDate >= DateOnly.FromDateTime(start))
            //    .Where(e => e.CompanyId == model.Ref_CompanyId &&
            //                e.LocationId == model.Ref_LocationId)
            //    .ToListAsync();
            var employees = await _db.EmploymentDetails
    .Include(e => e.Employee)
    .Where(e => e.LastWorkingDate == null || e.LastWorkingDate >= DateOnly.FromDateTime(start))
    .Where(e => e.CompanyId == model.Ref_CompanyId &&
                e.LocationId == model.Ref_LocationId)
    //  ADD THIS CONDITION
    .Where(e => string.IsNullOrEmpty(model.EmployeeCategory)
                || e.EmployeeCategoryId.ToString() == model.EmployeeCategory)
    .ToListAsync();
            foreach (var emp in employees)
            {
                DateTime endMonth = end;
                if (emp.LastWorkingDate != null)
                {
                    endMonth = DateOnly.FromDateTime(end) > emp.LastWorkingDate!.Value
                                     ? emp.LastWorkingDate.Value.ToDateTime(TimeOnly.MinValue) : end;
                }
                var cal = await BuildUnifiedCalendar(
                    emp.EmployeeId, start, endMonth,
                    model.Ref_CompanyId, model.Ref_LocationId);

                int sandwichAbsent = await ApplySandwich(
                  cal,
                  emp.EmployeeId,
                  end
                );

                decimal present = 0, absent = 0, leave = 0, holiday = 0, weekoff = 0, od = 0;

                foreach (var d in cal.Values)
                {
                    present += d.Present;
                    absent += d.Absent;
                    leave += d.Leave;
                    holiday += d.Holiday;
                    weekoff += d.WeekOff;
                    od += d.OD;
                }

                decimal totalPayDays =
                    present + leave + holiday + weekoff + od;



                _db.TempAttendanceCalculation.Add(new TempAttendanceCalculation
                {
                    EmployeeId = emp.EmployeeId,
                    // EmpName = emp.FirstName + " " + emp.LastName,
                    EmpName = emp.Employee != null
                        ? emp.Employee.GetFullName()
                        : "No Name"
                    ,
                    Month = model.Month,
                    Year = model.Year,
                    Ref_CompanyId = model.Ref_CompanyId,
                    Ref_LocationId = model.Ref_LocationId,

                    PresentDays = present,
                    AbsentDays = absent,
                    LeaveDays = leave,
                    HolidayDays = holiday,
                    WeekOffDays = weekoff,

                    ODFullDays = (int)Math.Floor(od),
                    ODHalfDays = od % 1,

                    SandwichAbsentDays = sandwichAbsent,
                    TotalPayDays = totalPayDays,

                    SandwichRemark = sandwichAbsent > 0 ? "Sandwich applied" : null
                });
            }

            await _db.SaveChangesAsync();
            TempData["Debug"] = "Payroll calculated with unified engine (full + half supported).";
            var temp_data = await _db.TempAttendanceCalculation
                .Where(x =>
                x.Month == model.Month &&
                x.Year == model.Year &&
                x.Ref_CompanyId == model.Ref_CompanyId &&
                x.Ref_LocationId == model.Ref_LocationId)
                .Select(x => new PayrollEmployeeRow_Agro
                {
                    EmployeeId = x.EmployeeId,
                    EmployeeCode = _db.Employees
        .Where(e => e.Id == x.EmployeeId)
        .Select(e => e.EmployeeCode)
        .FirstOrDefault(),
                    EmployeeName = x.EmpName,

                    PresentDays = x.PresentDays,
                    HalfDays = x.HalfDays,
                    AbsentDays = x.AbsentDays,
                    Holidays = x.HolidayDays,
                    WeekOffs = x.WeekOffDays,
                    LeaveDays = x.LeaveDays,
                    ODFullDays = x.ODFullDays,
                    ODHalfDays = x.ODHalfDays,
                    TotalPayDays = x.TotalPayDays,
                    SandwichRemark = x.SandwichRemark
                })
                .ToListAsync();
            model.Employees = temp_data;
            HttpContext.Session.SetString("PAYROLL_EMPLOYEES", JsonSerializer.Serialize(temp_data));
            await LoadDropdowns(model);
            return View("Index", model);
        }
        [HttpPost]
        public async Task<IActionResult> CalculateSalary(PayrollCalculationViewModel_Agro model)
        {
            int monthDays = DateTime.DaysInMonth(model.Year, model.Month);

            var empJson = HttpContext.Session.GetString("PAYROLL_EMPLOYEES");
            if (string.IsNullOrEmpty(empJson))
            {
                TempData["Debug"] = "Please calculate attendance first.";
                await LoadDropdowns(model);
                return View("Index", model);
            }

            model.Employees =
                JsonSerializer.Deserialize<List<PayrollEmployeeRow_Agro>>(empJson);

            model.SalaryRows = new List<PayrollEmployeeSalaryRow_Agro>();

            foreach (var emp in model.Employees)
            {
                decimal totalEarning = 0;
                decimal totalDeduction = 0;

                var row = new PayrollEmployeeSalaryRow_Agro
                {
                    EmployeeId = emp.EmployeeId,
                    EmployeeCode = emp.EmployeeCode,
                    EmployeeName = emp.EmployeeName
                };

                decimal ratio = emp.TotalPayDays / monthDays;

                var breakups = await _db.EmployeeSalaryBreakups
                    .Where(x => x.EmployeeId == emp.EmployeeId && x.IsVisible && x.BreakupToDate == null)
                    .ToListAsync();

                foreach (var h in breakups)
                {
                    // STEP 1: RAW CALCULATION
                    decimal rawAmount = h.Amount * ratio;

                    // STEP 2: HEALTH INSURANCE FIXED
                    if (!string.IsNullOrWhiteSpace(h.PayrollHeadName) &&
                        h.PayrollHeadName.Trim().Equals("Health Insurance", StringComparison.OrdinalIgnoreCase))
                    {
                        rawAmount = h.Amount;
                    }

                    string headType = (h.HeadType ?? "").Trim().ToLower();
                    string headName = (h.PayrollHeadName ?? "").Trim();

                    decimal calculatedAmount;

                    // ================= DEDUCTION =================
                    if (headType == "deduction")
                    {
                        if (headName.Equals("ESIEmployee", StringComparison.OrdinalIgnoreCase) ||
                            headName.Equals("ESIEmployer", StringComparison.OrdinalIgnoreCase))
                        {
                            calculatedAmount = RoundAlwaysUp(rawAmount);
                        }
                        else
                        {
                            calculatedAmount = Math.Round(rawAmount, 0);
                        }

                        row.Deductions[headName] = calculatedAmount;
                        totalDeduction += calculatedAmount;
                    }
                    else if (headType == "earning")
                    {
                        calculatedAmount = Math.Round(rawAmount, 0);

                        row.Earnings[headName] = calculatedAmount;

                        if (!headName.Equals("Gross", StringComparison.OrdinalIgnoreCase))
                        {
                            totalEarning += calculatedAmount;
                        }
                    }
                    else if (headType == "employer_statutory_contributions")
                    {
                        calculatedAmount = Math.Round(rawAmount, 0);

                        row.EmployerContributions[headName] = calculatedAmount;
                    }
                }

                // ================= VARIABLE DEDUCTIONS =================
                var variableDeductions = await _db.PayrollEmployeeDeductions
                    .Where(d =>
                        d.EmployeeId == emp.EmployeeId &&
                        d.Month == model.Month &&
                        d.Year == model.Year)
                    .ToListAsync();

                foreach (var d in variableDeductions)
                {
                    row.Deductions[d.HeadName] = d.Amount;
                    totalDeduction += d.Amount;
                }
                // ================= EMI LOAN DEDUCTION =================

                var loans = await _db.EmployeeLoanApplications
                    .Where(l =>
                        l.EmployeeId == emp.EmployeeId &&
                        l.Status == "Approved" &&
                        l.EMIStartDate != null)
                    .ToListAsync();

                foreach (var loan in loans)
                {
                    DateTime emiDate = loan.EMIStartDate.Value;

                    int tenure = loan.RequestedTenureMonths ?? 0;

                    for (int i = 0; i < tenure; i++)
                    {
                        // MATCH CURRENT PAYROLL MONTH/YEAR
                        if (emiDate.Month == model.Month &&
                            emiDate.Year == model.Year)
                        {
                            // CHECK SKIP EMI
                            bool isSkipped = await _db.LoanEMISkipRequests
                                .AnyAsync(s =>
                                    s.LoanId == loan.Id &&
                                    s.SkipMonth == model.Month &&
                                    s.SkipYear == model.Year &&
                                    s.Status == "Approved");

                            // SKIP EMI IF APPROVED
                            if (isSkipped)
                                break;

                            decimal emiAmount = loan.EMIAmount;

                            // GET LOAN TYPE NAME
                            string? loanTypeName = await _db.LookupDetails
                                .Where(x => x.Id == loan.LoanTypeId)
                                .Select(x => x.DetailName)
                                .FirstOrDefaultAsync();

                            string headName =
                                !string.IsNullOrWhiteSpace(loanTypeName)
                                ? loanTypeName
                                : "Loan EMI";

                            // ADD OR UPDATE DEDUCTION
                            if (row.Deductions.ContainsKey(headName))
                            {
                                row.Deductions[headName] += emiAmount;
                            }
                            else
                            {
                                row.Deductions.Add(headName, emiAmount);
                            }

                            totalDeduction += emiAmount;

                            break;
                        }

                        emiDate = emiDate.AddMonths(1);
                    }
                }
                // 🔥 FINAL ROUNDING ONLY HERE
                row.TotalEarnings = Math.Round(totalEarning, 0);
                row.TotalDeductions = Math.Round(totalDeduction, 0);
                row.NetPay = Math.Round(row.TotalEarnings - row.TotalDeductions, 0);

                model.SalaryRows.Add(row);
            }

            // SAVE SESSION
            HttpContext.Session.SetString(
                "PAYROLL_SALARY",
                JsonSerializer.Serialize(model.SalaryRows)
            );

            HttpContext.Session.SetInt32("SALARY_MONTH", model.Month);
            HttpContext.Session.SetInt32("SALARY_YEAR", model.Year);

            TempData["Debug"] = "Salary calculated successfully.";

            await LoadDropdowns(model);
            return View("Index", model);
        }
        //[HttpPost]
        //public async Task<IActionResult> CalculateSalary(PayrollCalculationViewModel_Agro model)
        //{
        //    int monthDays = DateTime.DaysInMonth(model.Year, model.Month);

        //    var empJson = HttpContext.Session.GetString("PAYROLL_EMPLOYEES");
        //    if (string.IsNullOrEmpty(empJson))
        //    {
        //        TempData["Debug"] = "Please calculate attendance first.";
        //        await LoadDropdowns(model);
        //        return View("Index", model);
        //    }

        //    model.Employees =
        //        JsonSerializer.Deserialize<List<PayrollEmployeeRow_Agro>>(empJson);

        //    model.SalaryRows = new List<PayrollEmployeeSalaryRow_Agro>();

        //    foreach (var emp in model.Employees)
        //    {
        //        decimal totalEarning = 0;
        //        decimal totalDeduction = 0;

        //        var row = new PayrollEmployeeSalaryRow_Agro
        //        {
        //            EmployeeId = emp.EmployeeId,
        //            EmployeeName = emp.EmployeeName
        //        };

        //        decimal ratio = emp.TotalPayDays / monthDays;

        //        //  GET ALL HEADS DEFINED FOR EMPLOYEE
        //        var breakups = await _db.EmployeeSalaryBreakups
        //            .Where(x => x.EmployeeId == emp.EmployeeId && x.IsVisible && x.BreakupToDate == null)
        //            .ToListAsync();
        //        foreach (var h in breakups)
        //        {
        //            // ✅ STEP 1: Calculate raw amount FIRST
        //            decimal rawAmount = h.Amount * ratio;

        //            // ✅ STEP 2: Override ONLY for Health Insurance
        //            if (!string.IsNullOrWhiteSpace(h.PayrollHeadName) &&
        //                h.PayrollHeadName.Trim().Equals("Health Insurance", StringComparison.OrdinalIgnoreCase))
        //            {
        //                rawAmount = h.Amount; // 💥 FIXED AMOUNT
        //            }

        //            // ✅ STEP 3: Existing logic continues SAME
        //            string headType = (h.HeadType ?? "").Trim().ToLower();
        //            string headName = (h.PayrollHeadName ?? "").Trim();

        //            decimal calculatedAmount;

        //            // ================= DEDUCTION =================
        //            if (headType == "deduction")
        //            {
        //                if (headName.Equals("ESIEmployee", StringComparison.OrdinalIgnoreCase) ||
        //                    headName.Equals("ESIEmployer", StringComparison.OrdinalIgnoreCase))
        //                {
        //                    calculatedAmount = RoundAlwaysUp(rawAmount);
        //                }
        //                else
        //                {
        //                    calculatedAmount = RoundNormal(rawAmount);
        //                }

        //                row.Deductions[headName] = calculatedAmount;
        //                totalDeduction += calculatedAmount;
        //            }

        //            // ================= EARNING =================
        //            else if (headType == "earning")
        //            {
        //                calculatedAmount = RoundNormal(rawAmount);

        //                row.Earnings[headName] = calculatedAmount;

        //                if (!headName.Equals("Gross", StringComparison.OrdinalIgnoreCase))
        //                {
        //                    totalEarning += calculatedAmount;
        //                }
        //            }

        //            // ================= EMPLOYER =================
        //            else if (headType == "employer_statutory_contributions")
        //            {
        //                calculatedAmount = RoundNormal(rawAmount);
        //                row.EmployerContributions[headName] = calculatedAmount;
        //            }
        //        }
        //        //foreach (var h in breakups)
        //        //{

        //        //    decimal rawAmount = h.Amount * ratio;

        //        //    string headType = (h.HeadType ?? "").Trim().ToLower();
        //        //    string headName = (h.PayrollHeadName ?? "").Trim();

        //        //    decimal calculatedAmount;

        //        //    // ================= DEDUCTION ROUNDING =================
        //        //    if (headType == "deduction")
        //        //    {
        //        //        // 🔥 ESI RULE: ALWAYS ROUND UP
        //        //        if (headName.Equals("ESIEmployee", StringComparison.OrdinalIgnoreCase) ||
        //        //            headName.Equals("ESIEmployer", StringComparison.OrdinalIgnoreCase))
        //        //        {
        //        //            calculatedAmount = RoundAlwaysUp(rawAmount);
        //        //        }
        //        //        else
        //        //        {
        //        //            calculatedAmount = RoundNormal(rawAmount);
        //        //        }

        //        //        row.Deductions[headName] = calculatedAmount;
        //        //        totalDeduction += calculatedAmount;
        //        //    }

        //        //    // ================= EARNINGS =================
        //        //    else if (headType == "earning")
        //        //    {
        //        //        calculatedAmount = RoundNormal(rawAmount);

        //        //        row.Earnings[headName] = calculatedAmount;

        //        //        // ❌ Exclude Gross from Total Earnings
        //        //        if (!headName.Equals("Gross", StringComparison.OrdinalIgnoreCase))
        //        //        {
        //        //            totalEarning += calculatedAmount;
        //        //        }
        //        //    }

        //        //    // ================= EMPLOYER CONTRIBUTION =================
        //        //    else if (headType == "employer_statutory_contributions")
        //        //    {
        //        //        calculatedAmount = RoundNormal(rawAmount);
        //        //        row.EmployerContributions[headName] = calculatedAmount;
        //        //    }
        //        //}


        //        // ================= VARIABLE DEDUCTIONS (MONTH-WISE) =================
        //        var variableDeductions = await _db.PayrollEmployeeDeductions
        //            .Where(d =>
        //                d.EmployeeId == emp.EmployeeId &&
        //                d.Month == model.Month &&
        //                d.Year == model.Year)
        //            .ToListAsync();

        //        foreach (var d in variableDeductions)
        //        {
        //            row.Deductions[d.HeadName] = d.Amount;
        //            totalDeduction += d.Amount;
        //        }

        //        row.TotalEarnings = totalEarning;
        //        row.TotalDeductions = totalDeduction;
        //        row.NetPay = totalEarning - totalDeduction;

        //        model.SalaryRows.Add(row);
        //    }

        //    // SAVE SNAPSHOT
        //    HttpContext.Session.SetString(
        //        "PAYROLL_SALARY",
        //        JsonSerializer.Serialize(model.SalaryRows)
        //    );
        //    HttpContext.Session.SetInt32("SALARY_MONTH", model.Month);
        //    HttpContext.Session.SetInt32("SALARY_YEAR", model.Year);
        //    TempData["Debug"] = "Salary calculated successfully.";
        //    await LoadDropdowns(model);
        //    return View("Index", model);
        //}


        private decimal RoundNormal(decimal value)
        {
            return Math.Round(value, 0, MidpointRounding.AwayFromZero);
        }

        private decimal RoundAlwaysUp(decimal value)
        {
            return Math.Ceiling(value);
        }



        [HttpGet]
        public async Task<IActionResult> GetLocations(int companyId)
        {
            var allowedLocations =
                await _userAccessHelper.GetAccessibleLocationsAsync(companyId);

            var locations = await _db.LocationMasters
                .Where(l => l.IsActive) // ACTIVE ONLY
                .Where(l => l.Ref_CompanyId == companyId)
                .Where(l => allowedLocations.Contains(l.LocationId))
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName
                })
                .ToListAsync();

            return Json(locations);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PostPayroll(PayrollCalculationViewModel_Agro model)
        {
            var empJson = HttpContext.Session.GetString("PAYROLL_EMPLOYEES");
            var salJson = HttpContext.Session.GetString("PAYROLL_SALARY");

            if (string.IsNullOrEmpty(empJson) || string.IsNullOrEmpty(salJson))
            {
                TempData["Debug"] = "Please calculate attendance and salary first.";
                await LoadDropdowns(model);
                return View("Index", model);
            }

            var employees = JsonSerializer.Deserialize<List<PayrollEmployeeRow_Agro>>(empJson)!;
            var salaries = JsonSerializer.Deserialize<List<PayrollEmployeeSalaryRow_Agro>>(salJson)!;

            using var tx = await _db.Database.BeginTransactionAsync();

            try
            {
                foreach (var emp in employees)
                {
                    bool exists = await _db.PayrollMonthly_Agro.AnyAsync(x =>
                        x.EmployeeId == emp.EmployeeId &&
                        x.Month == model.Month &&
                        x.Year == model.Year);

                    if (exists) continue;

                    var salary = salaries.First(x => x.EmployeeId == emp.EmployeeId);

                    var header = new PayrollMonthly_Agro
                    {
                        EmployeeId = emp.EmployeeId,
                        EmpName = emp.EmployeeName,
                        CompanyId = model.Ref_CompanyId,
                        LocationId = model.Ref_LocationId,
                        CategoryId = Convert.ToInt32(model.EmployeeCategory),
                        Month = model.Month,
                        Year = model.Year,

                        PresentDays = emp.PresentDays,
                        HalfDays = emp.HalfDays,
                        AbsentDays = emp.AbsentDays,
                        LeaveDays = emp.LeaveDays,
                        HolidayDays = emp.Holidays,
                        WeekOffDays = emp.WeekOffs,
                        ODFullDays = emp.ODFullDays,
                        ODHalfDays = emp.ODHalfDays,
                        SandwichAbsentDays = emp.SandwichAbsentDays,
                        TotalPayDays = emp.TotalPayDays,

                        TotalEarnings = Math.Round(salary.TotalEarnings, 2),
                        TotalDeductions = Math.Round(salary.TotalDeductions, 2),
                        NetPay = Math.Round(salary.NetPay, 2),

                        IsLocked = true,
                        CreatedDate = DateTime.Now
                    };

                    _db.PayrollMonthly_Agro.Add(header);
                    await _db.SaveChangesAsync(); // 🔥 PayrollId generated

                    // Earnings
                    foreach (var e in salary.Earnings)
                        AddDetail(header.PayrollId, e.Key, "Earning", e.Value);

                    // Deductions
                    foreach (var d in salary.Deductions)
                        AddDetail(header.PayrollId, d.Key, "Deduction", d.Value);

                    // Employer
                    foreach (var s in salary.EmployerContributions)
                        AddDetail(header.PayrollId, s.Key, "Employer", s.Value);

                    await _db.SaveChangesAsync();
                    _db.ChangeTracker.Clear(); // 🔥 FIX TRACKING ERROR
                }

                await tx.CommitAsync();
                TempData["Debug"] = "Payroll posted successfully.";
            }
            catch (DbUpdateException ex)
            {
                await tx.RollbackAsync();
                TempData["Debug"] = ex.InnerException?.Message ?? ex.Message;
            }

            await LoadDropdowns(model);
            return View("Index", model);
        }

        private void AddDetail(int payrollId, string head, string type, decimal amount)
        {
            if (string.IsNullOrWhiteSpace(head)) return;

            _db.PayrollMonthlyDetails_Agro.Add(new PayrollMonthlyDetails_Agro
            {
                PayrollId = payrollId,
                HeadName = head,
                HeadType = type,
                Amount = Math.Round(amount, 2)
            });
        }



        private decimal GetAmt(Dictionary<string, decimal>? dict, string key)
        {
            return dict != null && dict.TryGetValue(key, out var val)
                ? val
                : 0;
        }



        [HttpGet]
        public async Task<IActionResult> GetCategories(int companyId, int locationId)
        {
            var categories = await _db.CategoryMasters
                .Where(c =>
                    c.IsActive &&
                    c.CategoryType == "Employee" &&
                    c.Ref_CompanyId == companyId &&
                    c.Ref_LocationId == locationId)
                .Select(c => new SelectListItem
                {
                    Value = c.CategoryId.ToString(),
                    Text = c.CategoryName
                })
                .ToListAsync();

            return Json(categories);
        }



        private async Task LoadDropdowns(PayrollCalculationViewModel_Agro model)
        {
            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();

            // COMPANIES
            model.Companies = await _db.CompanyMasters
                .Where(c => c.IsActive)
                .Where(c => allowedCompanies.Contains(c.CompanyId))
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName,
                    Selected = c.CompanyId == model.Ref_CompanyId
                })
                .ToListAsync();

            // LOCATIONS
            if (model.Ref_CompanyId > 0)
            {
                var allowedLocations =
                    await _userAccessHelper.GetAccessibleLocationsAsync(model.Ref_CompanyId);

                model.Locations = await _db.LocationMasters
                    .Where(l => l.IsActive)
                    .Where(l => l.Ref_CompanyId == model.Ref_CompanyId)
                    .Where(l => allowedLocations.Contains(l.LocationId))
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName,
                        Selected = l.LocationId == model.Ref_LocationId
                    })
                    .ToListAsync();
            }

            // CATEGORIES
            // CATEGORIES
            if (model.Ref_CompanyId > 0 && model.Ref_LocationId > 0)
            {
                model.Categories = await _db.CategoryMasters
                    .Where(c =>
                        c.IsActive &&
                        c.CategoryType == "Employee" &&
                        c.Ref_CompanyId == model.Ref_CompanyId &&
                        c.Ref_LocationId == model.Ref_LocationId)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.CategoryName
                    })
                    .ToListAsync();
            }
        }

        private async Task<bool> IsNextDayAbsentAsync(int empCode, DateTime date)
        {
            var nextDay = date.AddDays(1);

            // Attendance
            var att = await _db.Server_AttendanceData.FirstOrDefaultAsync(a =>
                a.EmployeeId == empCode &&
                a.DateOffice.Date == nextDay &&
                a.InTime.HasValue &&
                a.OutTime.HasValue
            );
            bool hasAttendance = att?.InTime != null && att?.OutTime != null;
            double workedHrs = 0;
            DateTime d = new DateTime();
            if (hasAttendance)
            {
                var inDt = d.Add(att.InTime.Value);
                var outDt = d.Add(att.OutTime.Value);
                if (outDt <= inDt) outDt = outDt.AddDays(1);
                workedHrs = (outDt - inDt).TotalHours;
            }

            if (hasAttendance && workedHrs >= 4) return false;

            // Leave
            bool hasLeave = await _db.LeaveApply.AnyAsync(l =>
                l.EmployeeID == empCode &&
                l.ApprovalStatus == "Approved" &&
                l.StartDate.Date <= nextDay &&
                l.EndDate.Date >= nextDay);

            if (hasLeave) return false;

            // OD
            bool hasOD = await _db.OnDuties.AnyAsync(o =>
                o.EmployeeId == empCode &&
                o.Status == "Approved" &&
                o.FromDate.Date <= nextDay &&
                o.ToDate.Date >= nextDay);

            if (hasOD) return false;
            return true; // true = Absent
        }

        [HttpGet]
        public async Task<IActionResult> ExportAttendance(int month, int year, int companyId, int locationId)
        {
            var data = await _db.TempAttendanceCalculation
                .Where(x =>
                    x.Month == month &&
                    x.Year == year &&
                    x.Ref_CompanyId == companyId &&
                    x.Ref_LocationId == locationId)
                .ToListAsync();

            if (!data.Any())
                return RedirectToAction("Index");

            using var wb = new ClosedXML.Excel.XLWorkbook();
            var ws = wb.Worksheets.Add("Attendance");

            int row = 1;

            // HEADER
            ws.Cell(row, 1).Value = "Emp Id";
            ws.Cell(row, 2).Value = "Name";
            ws.Cell(row, 3).Value = "Present";
            ws.Cell(row, 4).Value = "Absent";
            ws.Cell(row, 5).Value = "Leave";
            ws.Cell(row, 6).Value = "Holiday";
            ws.Cell(row, 7).Value = "WeekOff";
            ws.Cell(row, 8).Value = "OD Full";
            ws.Cell(row, 9).Value = "OD Half";
            ws.Cell(row, 10).Value = "Total Pay Days";

            ws.Row(row).Style.Font.Bold = true;
            row++;

            foreach (var d in data)
            {
                var empCode = await _db.Employees
    .Where(e => e.Id == d.EmployeeId)
    .Select(e => e.EmployeeCode)
    .FirstOrDefaultAsync();

                ws.Cell(row, 1).Value = empCode;
                // ws.Cell(row, 1).Value = d.EmployeeId;
                ws.Cell(row, 2).Value = d.EmpName;
                ws.Cell(row, 3).Value = d.PresentDays;
                ws.Cell(row, 4).Value = d.AbsentDays;
                ws.Cell(row, 5).Value = d.LeaveDays;
                ws.Cell(row, 6).Value = d.HolidayDays;
                ws.Cell(row, 7).Value = d.WeekOffDays;
                ws.Cell(row, 8).Value = d.ODFullDays;
                ws.Cell(row, 9).Value = d.ODHalfDays;
                ws.Cell(row, 10).Value = d.TotalPayDays;

                row++;
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            wb.SaveAs(stream);
            stream.Position = 0;

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Attendance_{month}_{year}.xlsx"
            );
        }

        [HttpGet]
        public IActionResult ExportSalary(int month, int year)
        {
            var salJson = HttpContext.Session.GetString("PAYROLL_SALARY");

            if (string.IsNullOrEmpty(salJson))
            {
                TempData["Debug"] = "Please calculate salary first.";
                return RedirectToAction("Index");
            }

            //  VALIDATION (VERY IMPORTANT)
            var savedMonth = HttpContext.Session.GetInt32("SALARY_MONTH");
            var savedYear = HttpContext.Session.GetInt32("SALARY_YEAR");

            if (savedMonth != month || savedYear != year)
            {
                TempData["Debug"] = "Please calculate salary for selected month/year.";
                return RedirectToAction("Index");
            }

            var data = JsonSerializer.Deserialize<List<PayrollEmployeeSalaryRow_Agro>>(salJson);

            if (data == null || !data.Any())
                return RedirectToAction("Index");

            using var wb = new ClosedXML.Excel.XLWorkbook();
            var ws = wb.Worksheets.Add($"Salary_{month}_{year}");

            int row = 1;

            //  DYNAMIC HEADS
            var earningHeads = data.SelectMany(x => x.Earnings.Keys).Distinct().ToList();
            var deductionHeads = data.SelectMany(x => x.Deductions.Keys).Distinct().ToList();
            var statutoryHeads = data.SelectMany(x => x.EmployerContributions.Keys).Distinct().ToList();

            // ✅ TITLE
            ws.Cell(row, 1).Value = $"Salary Report - {month}/{year}";
            ws.Range(row, 1, row, 20).Merge().Style.Font.Bold = true;
            row++;

            int col = 1;

            // HEADER
            ws.Cell(row, col++).Value = "Emp Code";
            ws.Cell(row, col++).Value = "Name";

            foreach (var h in earningHeads)
                ws.Cell(row, col++).Value = h;

            ws.Cell(row, col++).Value = "Total Earnings";

            foreach (var h in deductionHeads)
                ws.Cell(row, col++).Value = h;

            foreach (var h in statutoryHeads)
                ws.Cell(row, col++).Value = h;

            ws.Cell(row, col++).Value = "Total Deduction";
            ws.Cell(row, col++).Value = "Net Pay";

            ws.Row(row).Style.Font.Bold = true;
            row++;

            // DATA
            foreach (var s in data)
            {
                col = 1;
                ws.Cell(row, col++).Value = s.EmployeeCode;
                // ws.Cell(row, col++).Value = s.EmployeeId;
                ws.Cell(row, col++).Value = s.EmployeeName;

                foreach (var h in earningHeads)
                    ws.Cell(row, col++).Value =
                        s.Earnings.ContainsKey(h) ? s.Earnings[h] : 0;

                ws.Cell(row, col++).Value = s.TotalEarnings;

                foreach (var h in deductionHeads)
                    ws.Cell(row, col++).Value =
                        s.Deductions.ContainsKey(h) ? s.Deductions[h] : 0;

                foreach (var h in statutoryHeads)
                    ws.Cell(row, col++).Value =
                        s.EmployerContributions.ContainsKey(h) ? s.EmployerContributions[h] : 0;

                ws.Cell(row, col++).Value = s.TotalDeductions;
                ws.Cell(row, col++).Value = s.NetPay;

                row++;
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            wb.SaveAs(stream);
            stream.Position = 0;

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Salary_{month}_{year}.xlsx"
            );
        }
    }


}
public class DayResult
{
    public decimal Present { get; set; }
    public decimal OD { get; set; }
    public decimal Leave { get; set; }
    public decimal Holiday { get; set; }
    public decimal WeekOff { get; set; }
    public decimal Absent { get; set; }

}



