using System.Globalization;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    [Authorize]
    public class AttendanceController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly IGraceService _grace;
        private readonly AttendanceStatusService _status;

        public AttendanceController(HRMSDbContext context, IGraceService grace, AttendanceStatusService status)
        {
            _context = context;
            _grace = grace;
            _status = status;
        }
        #region Index
        [HttpGet]
        public IActionResult Index()
        {
            var user = _context.Users.First(u => u.Username == User.Identity.Name);

            var model = new AttendanceViewModel
            {
                AttendanceType = "Daily",
                SelectedDate = DateTime.Today,
                Month = DateTime.Today.Month,
                Year = DateTime.Today.Year,
                Rows = new List<EmployeeAttendanceRow>()
            };
            var attendanceStatuses = _context.AttendanceRule
                .Where(r => r.IsActive && !r.IsDeleted && r.Status != null)
                .Select(r => r.Status)
                .ToList() ?? new List<string>();


            var leaveStatuses = _context.LookupDetails
                .Where(x => x.RefLookupId == 14 && x.DetailName != null)
                .Select(x => x.DetailName)
                .ToList() ?? new List<string>();

            model.ActiveStatuses = attendanceStatuses
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Union(leaveStatuses.Where(s => !string.IsNullOrWhiteSpace(s)))
                .Distinct()
                .OrderBy(s => s)
                .ToList();
            ViewBag.LoggedEmpCode = user.Username;
            ViewBag.Role = user.RoleName.ToLower();
            ViewBag.ApplyDefaultP = false;


            return View(model);
        }
        [HttpPost]
        public IActionResult Index(AttendanceViewModel model, string action)
        {
            var user = _context.Users.First(u => u.Username == User.Identity.Name);
            var role = user.RoleName.ToLower();

            ViewBag.LoggedEmpCode = user.Username;
            ViewBag.Role = role;

            var attendanceStatuses = _context.AttendanceRule
               .Where(r => r.IsActive && !r.IsDeleted && r.Status != null)
               .Select(r => r.Status)
               .ToList() ?? new List<string>();

            var leaveStatuses = _context.LookupDetails
                .Where(x => x.RefLookupId == 14 && x.DetailName != null)
                .Select(x => x.DetailName)
                .ToList() ?? new List<string>();

            model.ActiveStatuses = attendanceStatuses
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Union(leaveStatuses.Where(s => !string.IsNullOrWhiteSpace(s)))
                .Distinct()
                .OrderBy(s => s)
                .ToList();


            var allEmployees = GetEmployeesByRole(role, user.Username);

            model.PageSize = model.PageSize <= 0 ? 20 : model.PageSize;
            model.Page = model.Page <= 0 ? 1 : model.Page;
            model.TotalEmployees = allEmployees.Count;

            // ONLY CURRENT PAGE EMPLOYEES
            var pageEmployees = allEmployees
                .Skip((model.Page - 1) * model.PageSize)
                .Take(model.PageSize)
                .ToList();

            //  ALWAYS GENERATE ROW STRUCTURE FOR CURRENT PAGE
            model.Rows = GenerateRows(model, pageEmployees);

            //  LOAD EXISTING ATTENDANCE
            var existing = LoadAttendance(model, pageEmployees);
            FillGridWithExisting(model, existing);


            model.IsGenerated = true;

            return View(model);
        }

        #endregion

        #region Save Attendance
        private async Task EvaluateStatus(DateTime startDate, DateTime endDate)
        {
            var allAttendance = await _context.Attendance
                .Where(x => x.ADate >= startDate && x.ADate <= endDate)
                .ToListAsync();

            var empDict = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .ToDictionaryAsync(e => e.Id);

            var holidayList = await _context.HolidayMasters.Where(h => h.IsActive && h.HolidayFromDate <= endDate && h.HolidayToDate >= startDate).ToListAsync();
            var weekOffList = await _context.WeekOff.Where(w => w.Fromdate <= endDate && w.Todate >= startDate).ToListAsync();

            var shiftList = await _context.EmployeeShifts
                .Where(s => s.ShiftDate >= startDate && s.ShiftDate <= endDate)
                .Include(s => s.Shift)
                .ToListAsync();

            var shiftDict = shiftList
                .ToDictionary(s => (s.EmployeeId, s.ShiftDate.Date));

            var leaveList = await _context.LeaveApply
                .Where(l => l.StartDate <= endDate && l.EndDate >= startDate)
                .ToListAsync();

            var leaveDict = leaveList
                .GroupBy(l => l.EmployeeID)
                .ToDictionary(g => g.Key, g => g.ToList());

            var odList = await _context.OnDuties
                .Where(o => o.FromDate <= endDate && o.ToDate >= startDate)
                .ToListAsync();

            var odDict = odList
                .GroupBy(o => o.EmployeeId)
                .ToDictionary(g => g.Key, g => g.ToList());


            var penaltyList = _context.Penalties
                .Where(p => p.PenaltyDate >= startDate && p.PenaltyDate <= endDate && p.PenaltyType == "Attendance")
                .ToList();

            var penaltyDict = penaltyList.GroupBy(x => x.EmployeeId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var processed = _status.ProcessAttendanceBulk(
                allAttendance,
                startDate,
                endDate,
                empDict,
                holidayList,
                weekOffList,
                shiftDict,
                leaveDict,
                odDict,
                penaltyDict,
                halfDayThresholdHours: 4,
                fullDayThresholdHours: 8
            );
            var newRecords = processed.Where(x => x.Id == 0).ToList();
            if (newRecords.Any())
            {
                await _context.Attendance.AddRangeAsync(newRecords);
            }

            await _context.SaveChangesAsync();
        }
        [HttpPost]
        public async Task<IActionResult> SaveAttendanceApi([FromBody] AttendanceSaveDto model)
        {
            try
            {
                if (model?.Data == null || model.Data.Count == 0)
                    return BadRequest("No data to save");

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == User.Identity.Name);

                if (user == null)
                    return BadRequest("User not found");

                _context.ChangeTracker.AutoDetectChangesEnabled = false;

                var empIds = model.Data.Keys.ToList();

                // ============================================
                // EMPLOYEE SHIFT + SHIFTMASTER JOIN
                // ============================================

                var employeeShifts = await
                (
                    from es in _context.EmployeeShifts

                    join sm in _context.ShiftMasters
                        on es.ShiftId equals sm.ShiftId

                    select new
                    {
                        es.EmployeeId,
                        es.ShiftDate,

                        ShiftStartTime = sm.StartTime,
                        ShiftEndTime = sm.EndTime
                    }

                ).ToListAsync();

                // ============================================
                // SHIFT DICTIONARY
                // ============================================

                var shiftDict = employeeShifts
                    .GroupBy(x => (x.EmployeeId, x.ShiftDate.Date))
                    .ToDictionary(
                        g => g.Key,
                        g => g.First()
                    );

                // ============================================
                // ALL DATES
                // ============================================

                var allDates = new List<DateTime>();

                foreach (var emp in model.Data)
                {
                    foreach (var dateStr in emp.Value.Keys)
                    {
                        if (DateTime.TryParseExact(
                            dateStr,
                            "dd-MM-yyyy",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateTime d))
                        {
                            allDates.Add(d);
                        }
                    }
                }

                if (!allDates.Any())
                    return BadRequest("No valid dates found");

                DateTime tempMinDate = allDates.Min();
                DateTime tempMaxDate = allDates.Max();

                DateTime minDate =
                    new DateTime(tempMinDate.Year,
                                 tempMinDate.Month,
                                 1);

                DateTime maxMonthStart =
                    new DateTime(tempMaxDate.Year,
                                 tempMaxDate.Month,
                                 1);

                DateTime maxDate =
                    maxMonthStart.AddMonths(1).AddDays(-1);

                // ============================================
                // EXISTING ATTENDANCE
                // ============================================

                var existingAttendances = _context.Attendance
                    .Where(a =>
                        empIds.Contains(a.EmployeeId.ToString()) &&
                        a.ADate >= minDate &&
                        a.ADate <= maxDate)
                    .ToList();

                var lookup = existingAttendances
                    .GroupBy(a => $"{a.EmployeeId}|{a.ADate:yyyyMMdd}")
                    .ToDictionary(
                        g => g.Key,
                        g => g.OrderByDescending(x => x.Id).First()
                    );

                var newRecords = new List<Attendance>();

                // ============================================
                // MAIN LOOP
                // ============================================

                foreach (var emp in model.Data)
                {
                    if (!empIds.Contains(emp.Key))
                        continue;

                    int empId = int.Parse(emp.Key);

                    foreach (var day in emp.Value)
                    {
                        // ====================================
                        // DATE
                        // ====================================

                        if (!DateTime.TryParseExact(
                            day.Key,
                            "dd-MM-yyyy",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateTime date))
                            continue;

                        // ====================================
                        // STATUS
                        // ====================================

                        var status = day.Value?.Status?.Trim();

                        if (string.IsNullOrEmpty(status))
                            continue;

                        // ====================================
                        // TIME
                        // ====================================

                        TimeOnly? inTime = null;
                        TimeOnly? outTime = null;

                        if (!string.IsNullOrEmpty(day.Value.InTime))
                        {
                            inTime = TimeOnly.ParseExact(
                                day.Value.InTime,
                                "HH:mm",
                                null);
                        }

                        if (!string.IsNullOrEmpty(day.Value.OutTime))
                        {
                            outTime = TimeOnly.ParseExact(
                                day.Value.OutTime,
                                "HH:mm",
                                null);
                        }

                        // ====================================
                        // VALIDATION
                        // ====================================

                        if (status == "P" && inTime == null)
                            continue;

                        string key =
                            $"{empId}|{date:yyyyMMdd}";

                        // ====================================
                        // UPDATE EXISTING
                        // ====================================

                        if (lookup.TryGetValue(key, out var existing))
                        {
                            existing.Status = status;

                            // ================================
                            // GRACE IN
                            // ================================

                            if (inTime != null &&
                                existing.InTime != inTime)
                            {
                                await _grace.EvaluateGraceInTime(
                                    emp.Key,
                                    DateOnly.FromDateTime(date),
                                    existing);
                            }

                            existing.InTime = inTime;

                            // ================================
                            // GRACE OUT
                            // ================================

                            if (outTime != null &&
                                existing.OutTime != outTime)
                            {
                                await _grace.EvaluateGraceOutTime(
                                    emp.Key,
                                    DateOnly.FromDateTime(date),
                                    existing);
                            }

                            existing.OutTime = outTime;

                            // ================================
                            // WORKING HOURS
                            // ================================

                            if (inTime != null &&
                                outTime != null)
                            {
                                if (inTime < outTime)
                                {
                                    existing.TotalWorkingHours =
                                        TimeOnly.FromTimeSpan(
                                            outTime.Value - inTime.Value);
                                }
                                else
                                {
                                    var duration =
                                        (TimeSpan)
                                        (
                                            TimeSpan.FromHours(24)
                                            - inTime.Value.ToTimeSpan()
                                            + outTime.Value.ToTimeSpan()
                                        );

                                    existing.TotalWorkingHours =
                                        TimeOnly.FromTimeSpan(duration);
                                }

                                // ============================
                                // SHIFT LOOKUP
                                // ============================

                                shiftDict.TryGetValue(
                                    (empId, date.Date),
                                    out var empShift);

                                // ============================
                                // OVERTIME
                                // ============================

                                if (empShift != null)
                                {
                                    var overtimehours =
                                        await GetOvertimeHours(
                                            existing,
                                            empShift.ShiftStartTime,
                                            empShift.ShiftEndTime);

                                    existing.OvertimeHours =
                                        overtimehours;
                                }
                                else
                                {
                                    existing.OvertimeHours =
                                        new TimeOnly(0, 0);
                                }
                            }

                            existing.ModifiedBy = user.UserID;
                            existing.ModifiedDate = DateTime.Now;
                        }

                        // ====================================
                        // INSERT NEW
                        // ====================================

                        else
                        {
                            var temp = new Attendance
                            {
                                EmployeeId = empId,
                                ADate = date,

                                Status = status,

                                InTime = inTime,
                                OutTime = outTime,

                                CreatedBy = user.UserID,
                                CreatedDate = DateTime.Now
                            };

                            // ================================
                            // GRACE IN
                            // ================================

                            if (inTime != null)
                            {
                                await _grace.EvaluateGraceInTime(
                                    emp.Key,
                                    DateOnly.FromDateTime(date),
                                    temp);
                            }

                            // ================================
                            // GRACE OUT
                            // ================================

                            if (outTime != null)
                            {
                                await _grace.EvaluateGraceOutTime(
                                    emp.Key,
                                    DateOnly.FromDateTime(date),
                                    temp);
                            }

                            // ================================
                            // WORKING HOURS
                            // ================================

                            if (inTime != null &&
                                outTime != null)
                            {
                                if (inTime < outTime)
                                {
                                    temp.TotalWorkingHours =
                                        TimeOnly.FromTimeSpan(
                                            outTime.Value - inTime.Value);
                                }
                                else
                                {
                                    var duration =
                                        (TimeSpan)
                                        (
                                            TimeSpan.FromHours(24)
                                            - inTime.Value.ToTimeSpan()
                                            + outTime.Value.ToTimeSpan()
                                        );

                                    temp.TotalWorkingHours =
                                        TimeOnly.FromTimeSpan(duration);
                                }

                                // ============================
                                // SHIFT LOOKUP
                                // ============================

                                shiftDict.TryGetValue(
                                    (empId, date.Date),
                                    out var empShift);

                                // ============================
                                // OVERTIME
                                // ============================

                                if (empShift != null)
                                {
                                    var overtimehours =
                                        await GetOvertimeHours(
                                            temp,
                                            empShift.ShiftStartTime,
                                            empShift.ShiftEndTime);

                                    temp.OvertimeHours =
                                        overtimehours;
                                }
                                else
                                {
                                    temp.OvertimeHours =
                                        new TimeOnly(0, 0);
                                }
                            }

                            newRecords.Add(temp);
                        }
                    }
                }

                // ============================================
                // SAVE NEW RECORDS
                // ============================================

                if (newRecords.Any())
                {
                    await _context.Attendance
                        .AddRangeAsync(newRecords);
                }

                _context.ChangeTracker.AutoDetectChangesEnabled = true;

                await _context.SaveChangesAsync();

                // ============================================
                // STATUS EVALUATION
                // ============================================

                await EvaluateStatus(minDate, maxDate);

                return Ok("Attendance saved successfully");
            }
            catch (Exception ex)
            {
                _context.ChangeTracker.AutoDetectChangesEnabled = true;

                return StatusCode(500, ex.Message);
            }
        }
        //[HttpPost]
        //public async Task<IActionResult> SaveAttendanceApi([FromBody] AttendanceSaveDto model)
        //{
        //    try
        //    {
        //        if (model?.Data == null || model.Data.Count == 0)
        //            return BadRequest("No data to save");

        //        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == User.Identity.Name);

        //        if (user == null)
        //            return BadRequest("User not found");

        //        _context.ChangeTracker.AutoDetectChangesEnabled = false;

        //        var empIds = model.Data.Keys.ToList();


        //        var employeeShifts = await _context.EmployeeShifts
        //            .Include(x => x.Shift)
        //            .Select(x => new
        //            {
        //                EmployeeId = x.EmployeeId,
        //                ShiftStartTime = x.Shift.StartTime,
        //                ShiftEndTime = x.Shift.EndTime,
        //                ShiftDate = x.ShiftDate
        //            }).ToListAsync();

        //        var allDates = new List<DateTime>();

        //        foreach (var emp in model.Data)
        //        {
        //            foreach (var dateStr in emp.Value.Keys)
        //            {
        //                if (DateTime.TryParseExact(dateStr, "dd-MM-yyyy",
        //                    CultureInfo.InvariantCulture, DateTimeStyles.None,
        //                    out DateTime d))
        //                {
        //                    allDates.Add(d);
        //                }
        //            }
        //        }

        //        if (!allDates.Any())
        //            return BadRequest("No valid dates found");
        //        DateTime tempMinDate = allDates.Min();
        //        DateTime tempMaxDate = allDates.Max();
        //        DateTime minDate = new DateTime(tempMinDate.Year, tempMinDate.Month, 1);
        //        DateTime maxMonthStart = new DateTime(tempMaxDate.Year, tempMaxDate.Month, 1);
        //        DateTime maxDate = maxMonthStart.AddMonths(1).AddDays(-1);

        //        var existingAttendances = _context.Attendance
        //            .Where(a =>
        //                empIds.Contains(a.EmployeeId.ToString()) &&
        //                a.ADate >= minDate &&
        //                a.ADate <= maxDate)
        //            .ToList();

        //        var lookup = existingAttendances
        //            .GroupBy(a => $"{a.EmployeeId}|{a.ADate:yyyyMMdd}")
        //            .ToDictionary(
        //                g => g.Key,
        //                g => g.OrderByDescending(x => x.Id).First()
        //            );

        //        var newRecords = new List<Attendance>();

        //        foreach (var emp in model.Data)
        //        {
        //            if (!empIds.Contains(emp.Key))
        //                continue;

        //            int empId = int.Parse(emp.Key);

        //            foreach (var day in emp.Value)
        //            {
        //                if (!DateTime.TryParseExact(
        //                    day.Key,
        //                    "dd-MM-yyyy",
        //                    CultureInfo.InvariantCulture,
        //                    DateTimeStyles.None,
        //                    out DateTime date))
        //                    continue;

        //                var status = day.Value?.Status?.Trim();
        //                if (string.IsNullOrEmpty(status)) continue;

        //                TimeOnly? inTime = null;
        //                TimeOnly? outTime = null;


        //                if (!string.IsNullOrEmpty(day.Value.InTime))
        //                    inTime = TimeOnly.ParseExact(day.Value.InTime, "HH:mm", null);
        //                if (!string.IsNullOrEmpty(day.Value.OutTime))
        //                    outTime = TimeOnly.ParseExact(day.Value.OutTime, "HH:mm", null);

        //                if (status == "P" && inTime == null)
        //                    continue;

        //                string key = $"{empId}|{date:yyyyMMdd}";

        //                if (lookup.TryGetValue(key, out var existing))
        //                {
        //                    existing.Status = status;

        //                    if (inTime != null && existing.InTime != inTime)
        //                        await _grace.EvaluateGraceInTime(emp.Key, DateOnly.FromDateTime(date), existing);

        //                    existing.InTime = inTime;

        //                    if (outTime != null && existing.OutTime != outTime)
        //                        await _grace.EvaluateGraceOutTime(emp.Key, DateOnly.FromDateTime(date), existing);

        //                    existing.OutTime = outTime;
        //                    if (inTime != null && outTime != null)
        //                    {
        //                        if (inTime < outTime)
        //                        {
        //                            existing.TotalWorkingHours = TimeOnly.FromTimeSpan(outTime.Value - inTime.Value);
        //                        }
        //                        else
        //                        {
        //                            var duration = (TimeSpan)(TimeSpan.FromHours(24) - inTime.Value.ToTimeSpan() + outTime.Value.ToTimeSpan());
        //                            existing.TotalWorkingHours = TimeOnly.FromTimeSpan(duration);
        //                        }
        //                        var empShift = employeeShifts.FirstOrDefault(es => es.EmployeeId == empId && es.ShiftDate.Date == date.Date);
        //                        var overtimehours = await GetOvertimeHours(existing, empShift.ShiftStartTime, empShift.ShiftEndTime);
        //                        existing.OvertimeHours = overtimehours;
        //                    }
        //                    existing.ModifiedBy = user.UserID;
        //                    existing.ModifiedDate = DateTime.Now;
        //                }
        //                else
        //                {
        //                    var temp = new Attendance
        //                    {
        //                        EmployeeId = empId,
        //                        ADate = date,
        //                        Status = status,
        //                        InTime = inTime,
        //                        OutTime = outTime,
        //                        CreatedBy = user.UserID,
        //                        CreatedDate = DateTime.Now
        //                    };
        //                    newRecords.Add(temp);
        //                    if (inTime != null)
        //                        await _grace.EvaluateGraceInTime(emp.Key, DateOnly.FromDateTime(date), temp);

        //                    if (outTime != null)
        //                        await _grace.EvaluateGraceOutTime(emp.Key, DateOnly.FromDateTime(date), temp);
        //                    if (inTime != null && outTime != null)
        //                    {
        //                        if (inTime < outTime)
        //                        {
        //                            temp.TotalWorkingHours = TimeOnly.FromTimeSpan(outTime.Value - inTime.Value);
        //                        }
        //                        else
        //                        {
        //                            var duration = (TimeSpan)(TimeSpan.FromHours(24) - inTime.Value.ToTimeSpan() + outTime.Value.ToTimeSpan());
        //                            temp.TotalWorkingHours = TimeOnly.FromTimeSpan(duration);
        //                        }
        //                        var empShift = employeeShifts.FirstOrDefault(es => es.EmployeeId == empId && es.ShiftDate.Date == date.Date);
        //                        var overtimehours = await GetOvertimeHours(temp, empShift.ShiftStartTime, empShift.ShiftEndTime);
        //                        temp.OvertimeHours = overtimehours;
        //                    }
        //                }
        //            }
        //        }
        //        if (newRecords.Any())
        //            await _context.Attendance.AddRangeAsync(newRecords);

        //        _context.ChangeTracker.AutoDetectChangesEnabled = true;
        //        await _context.SaveChangesAsync();
        //        await EvaluateStatus(minDate, maxDate);
        //        return Ok("Attendance saved successfully");
        //    }
        //    catch (Exception ex)
        //    {
        //        _context.ChangeTracker.AutoDetectChangesEnabled = true;
        //        return StatusCode(500, ex.Message);
        //    }
        //}

        #endregion
        #region Get Overtime Hours
        private static async Task<TimeOnly>? GetOvertimeHours(Attendance attendance, TimeSpan shiftStart, TimeSpan shiftEnd)
        {

            TimeOnly inTime = attendance.InTime.Value;
            TimeOnly outTime = attendance.OutTime.Value;

            TimeSpan workedDuration;

            if (outTime >= inTime)
            {
                workedDuration = outTime.ToTimeSpan() - inTime.ToTimeSpan();
            }
            else
            {
                workedDuration = (TimeSpan.FromHours(24) - inTime.ToTimeSpan()) + outTime.ToTimeSpan();
            }
            TimeSpan shiftDuration;

            if (shiftEnd >= shiftStart)
            {
                shiftDuration = shiftEnd - shiftStart;
            }
            else
            {
                shiftDuration = (TimeSpan.FromHours(24) - shiftStart) + shiftEnd;
            }

            TimeSpan overtimeDuration = workedDuration - shiftDuration;
            TimeOnly result;
            if (overtimeDuration < TimeSpan.Zero)
            {
                overtimeDuration = TimeSpan.Zero;
            }
            if (attendance.Status == "P")
            {
                result = TimeOnly.FromTimeSpan(overtimeDuration);
            }
            else
            {
                result = TimeOnly.FromTimeSpan(workedDuration);
            }
            return result;
        }
        #endregion
        #region Helper Methods
        private void FillGridWithExisting(AttendanceViewModel model, List<Attendance> existing)
        {
            var lookup = existing
                .GroupBy(a => $"{a.EmployeeId}|{a.ADate:yyyyMMdd}")
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(x => x.Id).First()
                );

            foreach (var row in model.Rows)
            {
                foreach (var key in row.StatusPerDay.Keys.ToList())
                {
                    var date = DateTime.ParseExact(
                        key, "dd-MM-yyyy", CultureInfo.InvariantCulture);

                    var dbKey = row.EmployeeId + "|" + date.ToString("yyyyMMdd");

                    if (lookup.TryGetValue(dbKey, out var att))
                    {
                        // ✅ ALWAYS SHOW SAVED DATA
                        row.StatusPerDay[key] = new AttendanceDayVM1
                        {
                            Status = att.Status,
                            InTime = att.InTime,
                            OutTime = att.OutTime,
                        };
                    }
                }
            }
        }

        private List<Attendance> LoadAttendance(AttendanceViewModel model, List<Employee> pageEmployees)
        {
            var empIds = pageEmployees.Select(e => e.Id).ToList();

            var q = _context.Attendance
                .Where(a => empIds.Contains(a.EmployeeId));
            var selectedDate = model.SelectedDate.Date;
            if (model.AttendanceType == "Daily")
            {

                q = q.Where(a =>
                    a.ADate >= selectedDate &&
                    a.ADate < selectedDate.AddDays(1));
            }
            else if (model.AttendanceType == "Weekly")
            {
                int diff = (7 + (selectedDate.DayOfWeek - DayOfWeek.Monday)) % 7;
                DateTime start = selectedDate.AddDays(-diff);

                DateTime end = start.AddDays(7);

                q = q.Where(a => a.ADate >= start && a.ADate < end);
            }
            else
            {
                DateTime start = new DateTime(selectedDate.Year, selectedDate.Month, 1);
                DateTime end = start.AddMonths(1);

                q = q.Where(a => a.ADate >= start && a.ADate < end);
            }

            return q.AsNoTracking().ToList();
        }


        private List<EmployeeAttendanceRow> GenerateRows(AttendanceViewModel model, List<Employee> employees)
        {
            var rows = new List<EmployeeAttendanceRow>();

            var holidays = _context.HolidayMasters
                .Where(h => h.IsActive)
                .AsNoTracking()
                .ToList();

            var weekOffs = _context.WeekOff
                .AsNoTracking()
                .ToList();


            DateTime startDate;
            int totalDays;

            if (model.AttendanceType == "Daily")
            {
                startDate = model.SelectedDate;
                totalDays = 1;
            }
            else if (model.AttendanceType == "Weekly")
            {
                int diff = (7 + (model.SelectedDate.DayOfWeek - DayOfWeek.Monday)) % 7;
                startDate = model.SelectedDate.AddDays(-diff);
                totalDays = 7;
            }
            else
            {
                startDate = new DateTime(model.SelectedDate.Year, model.SelectedDate.Month, 1);
                totalDays = DateTime.DaysInMonth(model.SelectedDate.Year, model.SelectedDate.Month);
            }

            foreach (var emp in employees)
            {
                var row = new EmployeeAttendanceRow
                {
                    EmployeeId = emp.Id,
                    EmployeeCode = emp.EmployeeCode,

                    EmpName = emp.GetFullName(),
                    StatusPerDay = new Dictionary<string, AttendanceDayVM1>()
                };

                int companyId = emp.EmploymentDetails.CompanyId;
                int locationId = emp.EmploymentDetails.LocationId;
                int gradeId = emp.EmploymentDetails.GradeId ?? 0;
                int categoryId = emp.EmploymentDetails.EmployeeCategoryId ?? 0;


                var empHolidays = holidays
                    .Where(h =>
                        h.Ref_CompanyId == companyId &&
                        h.Ref_LocationId == locationId &&
                        h.HolidayFromDate.Year == model.Year &&
                        h.HolidayFromDate.Month == model.Month)
                    .ToList();

                var empWeekOffs = weekOffs
                    .Where(w =>
                        w.CompanyId == companyId &&
                        w.LocationId == locationId &&
                        (w.CategoryId == null || w.CategoryId == categoryId))
                    .ToList();
                var leaves = _context.LeaveApply
                    .Where(l =>
                        l.ApprovalStatus == "Approved" &&
                        l.DayType == "Full")
                    .AsNoTracking()
                    .ToList();

                var leaveTypeLookup = _context.LookupDetails
                    .AsNoTracking()
                    .ToDictionary(x => x.Id, x => x.DetailName);
                var empLeaves = leaves
                    .Where(l => l.EmployeeID == emp.Id)
                    .ToList();

                for (int i = 0; i < totalDays; i++)
                {
                    DateTime date = startDate.AddDays(i);
                    string key = date.ToString("dd-MM-yyyy");
                    string status = null;

                    // ✅ LEAVE (HIGHEST PRIORITY)
                    var leave = empLeaves.FirstOrDefault(l =>
                        date.Date >= l.StartDate.Date &&
                        date.Date <= l.EndDate.Date);

                    if (leave != null)
                    {
                        if (leaveTypeLookup.TryGetValue(leave.LeaveTypeID, out var leaveName))
                            status = leaveName;
                        else
                            status = "LEAVE";

                        row.StatusPerDay[key] = new AttendanceDayVM1
                        {
                            Status = status,
                            InTime = null,
                            OutTime = null
                        };

                        continue; // 🔥 VERY IMPORTANT
                    }

                    // ✅ HOLIDAY
                    bool isHoliday = empHolidays.Any(h =>
                        date.Date >= h.HolidayFromDate.Date &&
                        date.Date <= h.HolidayToDate.Date);

                    // ✅ WEEKOFF
                    bool isWeekOff = empWeekOffs.Any(w =>
                        date.Date >= w.Fromdate.Date &&
                        date.Date <= w.Todate.Date &&
                        (
                            string.Equals(date.DayOfWeek.ToString(), w.WeekOffDay1, StringComparison.OrdinalIgnoreCase)
                            ||
                            (!string.IsNullOrEmpty(w.WeekOffDay2) &&
                             string.Equals(date.DayOfWeek.ToString(), w.WeekOffDay2, StringComparison.OrdinalIgnoreCase))
                        ));

                    if (isHoliday && isWeekOff)
                        status = "WOH";
                    else if (isHoliday)
                        status = "HLD";
                    else if (isWeekOff)
                        status = "WO";

                    row.StatusPerDay[key] = new AttendanceDayVM1
                    {
                        Status = status,
                        InTime = null,
                        OutTime = null
                    };
                }

                rows.Add(row);
            }

            return rows;
        }


        private List<Employee> GetEmployeesByRole(string role, string empCode)
        {
            if (role == "employee")
                return _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e => e.EmployeeCode == empCode
                                && e.Status == "Active"
                                && e.EmploymentDetails != null)
                    .ToList();

            if (role == "admin" || role == "super admin")
                return _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e => e.Status == "Active"
                                && e.EmploymentDetails != null)
                    .ToList();

            return _context.Employees
                .Include(e => e.EmploymentDetails)
                .Where(e =>
                    e.Status == "Active" &&
                    e.EmploymentDetails != null &&
                    (e.EmploymentDetails.ReportingManager.EmployeeCode == empCode
                     || e.EmployeeCode == empCode))
                .ToList();
        }
        #endregion
    }
}
