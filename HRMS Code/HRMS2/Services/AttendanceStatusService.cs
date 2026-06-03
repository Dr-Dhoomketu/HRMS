#region Commented Out Methods shivi optimised (Not Used Currently)

//using DocumentFormat.OpenXml.Spreadsheet;
//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.EntityFrameworkCore;

//public class AttendanceStatusService
//{
//    private readonly HRMSDbContext _context;

//    public AttendanceStatusService(HRMSDbContext context)
//    {
//        _context = context;
//    }



//    public async Task<string> GetStatusAsync(ServerAttendanceData att)
//    {
//        if (att == null)
//            return "A";

//        int empId = att.EmployeeId;
//        DateTime workDate = att.DateOffice.Date;

//        bool isIn = att.InTime.HasValue && att.InTime.Value != TimeSpan.Zero;
//        bool isOut = att.OutTime.HasValue && att.OutTime.Value != TimeSpan.Zero;
//        bool hasAttendance = isIn && isOut;

//        decimal workedHours = hasAttendance
//            ? (decimal)(att.OutTime.Value - att.InTime.Value).TotalHours
//            : 0;

//        var emp = await _context.Employees
//            .Include(e => e.EmploymentDetails)
//            .FirstOrDefaultAsync(e => e.Id == empId);

//        if (emp?.EmploymentDetails == null)
//            return "A";

//        int companyId = emp.EmploymentDetails.CompanyId;
//        int locationId = emp.EmploymentDetails.LocationId;
//        string empCode = emp.EmployeeCode ?? "";

//        bool isHoliday = await _context.HolidayMasters.AnyAsync(h =>
//            h.IsActive &&
//            h.Ref_CompanyId == companyId &&
//            h.Ref_LocationId == locationId &&
//            workDate >= h.HolidayFromDate.Date &&
//            workDate <= h.HolidayToDate.Date);

//        bool isWeekOff = await _context.WeekOff.AnyAsync(w =>
//            w.CompanyId == companyId &&
//            w.LocationId == locationId &&
//            workDate >= w.Fromdate.Date &&
//            workDate <= w.Todate.Date &&
//            (w.WeekOffDay1 == workDate.DayOfWeek.ToString() ||
//             w.WeekOffDay2 == workDate.DayOfWeek.ToString()));


//        bool isShiftOff = false;

//        var shift = await _context.EmployeeShifts
//            .Where(s => s.EmployeeId == empId &&
//                        s.ShiftDate.Date == workDate)
//            .Join(_context.ShiftMasters,
//                  es => es.ShiftId,
//                  sm => sm.ShiftId,
//                  (es, sm) => sm)
//            .FirstOrDefaultAsync();

//        if (shift != null &&
//            shift.StartTime == TimeSpan.Zero &&
//            shift.EndTime == TimeSpan.Zero)
//        {
//            isShiftOff = true;
//        }

//        var penalty = await _context.Penalties
//            .FirstOrDefaultAsync(p =>
//                p.EmployeeId == empId &&
//                p.PenaltyDate.Date == workDate &&
//                p.PenaltyType == "Attendance");

//        if (penalty != null)
//        {
//            var penaltyRule = await _context.AttendanceRule
//                .Where(r =>
//                    r.IsAbsent &&
//                    r.IsActive &&
//                    !r.IsDeleted)
//                .Select(r => r.Status)
//                .FirstOrDefaultAsync();

//            if (!string.IsNullOrEmpty(penaltyRule))
//                return penaltyRule;
//        }

//        var leave = await _context.LeaveApply
//            .Where(l =>
//                l.EmployeeID == empId &&
//                l.ApprovalStatus == "Approved" &&
//                workDate >= l.StartDate.Date &&
//                workDate <= l.EndDate.Date)
//            .Select(l => new { l.LeaveTypeID, l.DayType })
//            .FirstOrDefaultAsync();

//        if (leave != null && leave.DayType == "Full")
//        {
//            var leaveName = await _context.LookupDetails
//                .Where(x => x.Id == leave.LeaveTypeID)
//                .Select(x => x.DetailName)
//                .FirstOrDefaultAsync();

//            return leaveName ?? "L";
//        }

//        bool hasOD = await _context.OnDuties.AnyAsync(o =>
//            o.EmployeeId == empId &&
//            o.Status == "Approved" &&
//            workDate >= o.FromDate.Date &&
//            workDate <= o.ToDate.Date);

//        if (hasOD && !isWeekOff && !isHoliday && !isShiftOff)
//            return "OD";

//        bool hasGatePass = await _context.GatePass.AnyAsync(g =>
//            g.EmployeeId == empId &&
//            g.GatePassDate.HasValue &&
//            g.GatePassDate.Value.Date == workDate &&
//            g.Status == "Approved");

//        if (hasGatePass && hasAttendance)
//            return "GP";

//        if (!hasAttendance && (isWeekOff || isHoliday || isShiftOff))
//        {
//            bool prevLoss = await IsLossDay(empId, workDate.AddDays(-1));
//            bool nextLoss = await IsLossDay(empId, workDate.AddDays(1));

//            if (prevLoss && nextLoss)
//                return "A";
//        }


//        if (isWeekOff || isShiftOff)
//            return "WO";

//        if (isHoliday)
//            return "HLD";

//        if (hasAttendance)
//        {
//            if (workedHours >= 6)
//                return "P";

//            if (workedHours >= 4)
//                return "HLF";
//        }

//        return "A";
//    }

//    public async Task<string> GetStatusAsync(Attendance att)
//    {
//        if (att == null)
//            return "A";

//        int empId = att.EmployeeId;
//        DateTime date = att.ADate.Date;

//        bool hasAttendance = att.InTime.HasValue && att.OutTime.HasValue;

//        double hours = 0;
//        if (hasAttendance)
//        {
//            if (att.InTime < att.OutTime)
//            {
//                hours = (att.OutTime.Value - att.InTime.Value).TotalHours;
//            }
//            else
//            {
//                hours = (TimeSpan.FromHours(24) - att.InTime.Value.ToTimeSpan() + att.OutTime.Value.ToTimeSpan()).TotalHours;
//            }
//        }

//        var emp = await _context.Employees
//            .Include(e => e.EmploymentDetails)
//            .FirstOrDefaultAsync(e => e.Id == empId);

//        if (emp?.EmploymentDetails == null)
//            return "A";

//        int companyId = emp.EmploymentDetails.CompanyId;
//        int locationId = emp.EmploymentDetails.LocationId;

//        // Holiday
//        bool isHoliday = await _context.HolidayMasters.AnyAsync(h =>
//            h.IsActive &&
//            h.Ref_CompanyId == companyId &&
//            h.Ref_LocationId == locationId &&
//            date >= h.HolidayFromDate.Date &&
//            date <= h.HolidayToDate.Date);

//        // WeekOff
//        bool isWeekOff = await _context.WeekOff.AnyAsync(w =>
//            w.CompanyId == companyId &&
//            w.LocationId == locationId &&
//            date >= w.Fromdate.Date &&
//            date <= w.Todate.Date &&
//            (w.WeekOffDay1 == date.DayOfWeek.ToString() ||
//             w.WeekOffDay2 == date.DayOfWeek.ToString()));

//        // ShiftOff
//        bool isShiftOff = await _context.EmployeeShifts
//            .Where(s => s.EmployeeId == empId && s.ShiftDate.Date == date)
//            .Join(_context.ShiftMasters,
//                es => es.ShiftId,
//                sm => sm.ShiftId,
//                (es, sm) => sm)
//            .AnyAsync(sm => sm.StartTime == TimeSpan.Zero && sm.EndTime == TimeSpan.Zero);

//        // Leave
//        var leave = await _context.LeaveApply
//            .Where(l =>
//                l.EmployeeID == empId &&
//                l.ApprovalStatus == "Approved" &&
//                date >= l.StartDate.Date &&
//                date <= l.EndDate.Date)
//            .FirstOrDefaultAsync();

//        // OD
//        var od = await _context.OnDuties
//            .Where(o =>
//                o.EmployeeId == empId &&
//                o.Status == "Approved" &&
//                date >= o.FromDate.Date &&
//                date <= o.ToDate.Date)
//            .FirstOrDefaultAsync();

//        bool hasOD = od != null;

//        // Penalty
//        var penalty = await _context.Penalties
//            .FirstOrDefaultAsync(p =>
//                p.EmployeeId == empId &&
//                p.PenaltyDate.Date == date);

//        // Thresholds (align with bulk)
//        double halfDayThresholdHours = 4;   // adjust if needed
//        double fullDayThresholdHours = 8;

//        string status;


//        if (hasAttendance)
//        {
//            if (isHoliday)
//                status = "POH";
//            else if (isWeekOff || isShiftOff)
//                status = "POW";
//            else if (hasOD && leave != null)
//            {
//                if (od.HalfDay == 1 && leave.DayType == "Half")
//                    status = "HL-OD";
//                else if (od.HalfDay == 1 && leave.DayType == "Full")
//                    status = "L";
//                else
//                    status = "OD";
//            }
//            else if (hasOD)
//            {
//                status = od.HalfDay == 1
//                    ? (hours >= halfDayThresholdHours ? "OD-P" : "OD-A")
//                    : "OD";
//            }
//            else if (leave != null)
//            {
//                status = leave.DayType == "Half"
//                    ? (hours >= halfDayThresholdHours ? "HL-P" : "HL-A")
//                    : "POL";
//            }
//            else if (hours >= fullDayThresholdHours)
//                status = "P";
//            else if (hours >= halfDayThresholdHours)
//                status = "HLF";
//            else
//                status = "A";
//        }
//        else
//        {
//            if (hasOD && leave != null)
//            {
//                if (od.HalfDay == 1 && leave.DayType == "Half")
//                    status = "HL-OD";
//                else if (od.HalfDay == 1 && leave.DayType == "Full")
//                    status = "L";
//                else
//                    status = "OD";
//            }
//            else if (hasOD)
//                status = od.HalfDay == 1 ? "OD-A" : "OD";
//            else if (leave != null)
//                status = leave.DayType == "Half" ? "HL-A" : "L";
//            else if (isHoliday)
//                status = "HLD";
//            else if (isWeekOff || isShiftOff)
//                status = "WO";
//            else
//                status = "A";
//        }

//        // ========================
//        // Penalty (same as bulk)
//        // ========================
//        if (penalty != null)
//        {
//            if (penalty.PenaltyType == "FullDay")
//            {
//                status = "A";
//            }
//            else if (penalty.PenaltyType == "HalfDay")
//            {
//                if (status == "P") status = "HLF";
//                else if (status == "HLF") status = "A";
//                else if (status == "OD" || status == "OD-P") status = "OD-A";
//                else if (status == "POL") status = "L";
//                else if (status == "HL-P") status = "HL-A";
//                else if (status == "HL-OD") status = "HL-A";
//            }
//        }

//        return status;
//    }


//    public List<Attendance> ProcessAttendanceBulk(
//        List<Attendance> attendances,
//        DateTime startDate,
//        DateTime endDate,
//        Dictionary<int, Employee> empDict,
//        List<HolidayMaster> holidayList,
//        List<WeekOff> weekOffList,
//        Dictionary<(int, DateTime), EmployeeShift> shiftDict,
//        Dictionary<int, List<LeaveApply>> leaveDict,
//        Dictionary<int, List<OnDuty>> odDict,
//        Dictionary<int, List<Penalty>> penaltyDict,
//        double halfDayThresholdHours,
//        double fullDayThresholdHours)
//    {
//        var now = DateTime.Now;

//        var allDates = Enumerable.Range(0, (endDate - startDate).Days + 1)
//            .Select(d => startDate.AddDays(d))
//            .ToList();
//        var existingSet = attendances
//            .Select(a => (a.EmployeeId, a.ADate.Date))
//            .ToHashSet();

//        var missing = new List<Attendance>();

//        foreach (var empId in empDict.Keys)
//        {
//            foreach (var date in allDates)
//            {
//                if (!existingSet.Contains((empId, date)))
//                {
//                    missing.Add(new Attendance
//                    {
//                        EmployeeId = empId,
//                        ADate = date,
//                        Status = "A",
//                        InTime = null,
//                        OutTime = null,
//                        TotalWorkingHours = null,
//                        CreatedBy = 0,
//                        CreatedDate = now,
//                    });
//                }
//            }
//        }

//        if (missing.Count > 0)
//            attendances.AddRange(missing);


//        var holidayGroups = holidayList
//            .GroupBy(h => (h.Ref_CompanyId, h.Ref_LocationId))
//            .ToDictionary(g => g.Key, g => g.ToList());

//        var weekOffGroups = weekOffList
//            .GroupBy(w => (w.CompanyId, w.LocationId))
//            .ToDictionary(g => g.Key, g => g.ToList());


//        foreach (var attendance in attendances)
//        {
//            if (!empDict.TryGetValue(attendance.EmployeeId, out var emp))
//                continue;

//            var empDetails = emp.EmploymentDetails;
//            if (empDetails == null)
//                continue;

//            var date = attendance.ADate.Date;

//            bool hasAttendance = attendance.InTime.HasValue && attendance.OutTime.HasValue;

//            // ✅ Working hours calculation
//            if (hasAttendance)
//            {
//                if (attendance.InTime < attendance.OutTime)
//                {
//                    attendance.TotalWorkingHours =
//                        TimeOnly.FromTimeSpan(attendance.OutTime.Value - attendance.InTime.Value);
//                }
//                else
//                {
//                    var duration = TimeSpan.FromHours(24)
//                        - attendance.InTime.Value.ToTimeSpan()
//                        + attendance.OutTime.Value.ToTimeSpan();

//                    attendance.TotalWorkingHours = TimeOnly.FromTimeSpan(duration);
//                }
//            }

//            double hours = attendance.TotalWorkingHours?.ToTimeSpan().TotalHours ?? 0;

//            if (hours < 0)
//                continue;

//            // ✅ Checks
//            bool isHoliday = holidayGroups.TryGetValue((empDetails.CompanyId, empDetails.LocationId), out var empHolidays)
//                && empHolidays.Any(h => date >= h.HolidayFromDate.Date && date <= h.HolidayToDate.Date);



//            bool isWeekOff = weekOffGroups.TryGetValue((empDetails.CompanyId, empDetails.LocationId), out var empWeekOffs)
//                && empWeekOffs.Any(w =>
//                date >= w.Fromdate.Date &&
//                date <= w.Todate.Date &&
//                (w.WeekOffDay1 == date.DayOfWeek.ToString() ||
//                 w.WeekOffDay2 == date.DayOfWeek.ToString()));

//            bool isShiftOff = shiftDict.TryGetValue((attendance.EmployeeId, date), out var shift) &&
//                              shift.Shift.StartTime == TimeSpan.Zero &&
//                              shift.Shift.EndTime == TimeSpan.Zero;

//            // ✅ Leave fetch
//            LeaveApply leave = null;
//            if (leaveDict.TryGetValue(attendance.EmployeeId, out var leaves))
//            {
//                leave = leaves.FirstOrDefault(l =>
//                    date >= l.StartDate.Date && date <= l.EndDate.Date);
//            }

//            // ✅ OD fetch (IMPORTANT CHANGE)
//            OnDuty od = null;
//            if (odDict.TryGetValue(attendance.EmployeeId, out var odsList))
//            {
//                od = odsList.FirstOrDefault(o =>
//                    date >= o.FromDate.Date && date <= o.ToDate.Date);
//            }

//            Penalty penaly = penaltyDict.TryGetValue(attendance.EmployeeId, out var penalties) ?
//                penalties.FirstOrDefault(p => p.PenaltyDate.Date == date) : null;

//            bool hasOD = od != null;

//            string status;

//            if (hasAttendance)
//            {
//                if (isHoliday)
//                    status = "POH";
//                else if (isWeekOff || isShiftOff)
//                    status = "POW";
//                else if (hasOD && leave != null)
//                {
//                    if (od.HalfDay == 1 && leave.DayType == "Half")
//                        status = "HL-OD";

//                    else if (od.HalfDay == 1 && leave.DayType == "Full")
//                        status = "L";

//                    else
//                        status = "OD";

//                }
//                else if (hasOD)
//                {
//                    status = od.HalfDay == 1
//                     ? (hours >= halfDayThresholdHours ? "OD-P" : "OD-A")
//                     : "OD";
//                }
//                else if (leave != null)
//                {
//                    status = leave.DayType == "Half"
//                    ? (hours >= halfDayThresholdHours ? "HL-P" : "HL-A")
//                    : "POL";
//                }
//                else if (hours >= fullDayThresholdHours)
//                    status = "P";
//                else if (hours >= halfDayThresholdHours)
//                    status = "HLF";
//                else
//                    status = "A";
//            }
//            else
//            {
//                if (hasOD && leave != null)
//                {
//                    if (od.HalfDay == 1 && leave.DayType == "Half")
//                        status = "HL-OD";
//                    else if (od.HalfDay == 1 && leave.DayType == "Full")
//                        status = "L";
//                    else
//                        status = "OD";
//                }
//                else if (hasOD)
//                    status = od.HalfDay == 1 ? "OD-A" : "OD";
//                else if (leave != null)
//                    status = leave.DayType == "Half" ? "HL-A" : "L";
//                else if (isHoliday)
//                    status = "HLD";
//                else if (isWeekOff || isShiftOff)
//                    status = "WO";
//                else
//                    status = "A";
//            }

//            if (penaly != null)
//            {
//                attendance.PenaltyApplied = true;

//                if (penaly.PenaltyType == "FullDay")
//                {
//                    attendance.Penalty = 1.0;
//                    status = "A";
//                }
//                else if (penaly.PenaltyType == "HalfDay")
//                {
//                    attendance.Penalty = 0.5;

//                    if (status == "P") status = "HLF";
//                    else if (status == "HLF") status = "A";
//                    else if (status == "OD" || status == "OD-P") status = "OD-A";
//                    else if (status == "POL") status = "L";
//                    else if (status == "HL-P") status = "HL-A";
//                    else if (status == "HL-OD") status = "HL-A";
//                }
//            }
//            else
//            {
//                attendance.PenaltyApplied = false;
//                attendance.Penalty = 0.0;
//            }

//            attendance.Status = status;
//            attendance.ModifiedDate = now;
//        }
//        return attendances;
//    }


//    public List<Attendance> ApplySandwichPolicy(List<Attendance> attendances)
//    {
//        var grouped = attendances.GroupBy(a => a.EmployeeId);

//        foreach (var empGroup in grouped)
//        {
//            var records = empGroup
//                .OrderBy(a => a.ADate)
//                .ToList();

//            int n = records.Count;

//            for (int i = 0; i < n; i++)
//            {
//                // Start must be Leave or Absent
//                if (!IsLeaveOrAbsent(records[i].Status))
//                    continue;

//                int j = i + 1;

//                // Collect continuous WO/HLD block
//                while (j < n && IsSandwichCandidate(records[j].Status))
//                {
//                    j++;
//                }

//                // Now j is first non WO/HLD after block
//                if (j < n && IsLeaveOrAbsent(records[j].Status))
//                {
//                    // ✅ Sandwich confirmed → convert entire block
//                    for (int k = i + 1; k < j; k++)
//                    {
//                        if (records[k].SandwichApplied != true)
//                        {
//                            records[k].Status = "A";
//                            records[k].SandwichApplied = true;
//                        }
//                    }

//                    // Move i forward to skip processed block
//                    i = j - 1;
//                }
//            }
//        }

//        return attendances;
//    }
//    private bool IsSandwichCandidate(string status)
//    {
//        return status == "WO" || status == "HLD";
//    }

//    private bool IsLeaveOrAbsent(string status)
//    {
//        return status == "L" || status == "A";
//    }


//    private async Task<bool> IsLossDay(int empId, DateTime date)
//    {
//        var att = await _context.Server_AttendanceData
//            .FirstOrDefaultAsync(a =>
//                a.EmployeeId == empId &&
//                a.DateOffice.Date == date &&
//                a.InTime.HasValue &&
//                a.OutTime.HasValue);

//        if (att != null &&
//            (att.OutTime.Value - att.InTime.Value).TotalHours >= 4)
//            return false;

//        bool hasLeave = await _context.LeaveApply.AnyAsync(l =>
//            l.ApprovalStatus == "Approved" &&
//            l.StartDate.Date <= date &&
//            l.EndDate.Date >= date);

//        if (hasLeave)
//            return false;

//        bool hasGatePass = await _context.GatePass.AnyAsync(g =>
//            g.EmployeeId == empId &&
//            g.GatePassDate.HasValue &&
//            g.GatePassDate.Value.Date == date &&
//            g.Status == "Approved");

//        if (hasGatePass)
//            return false;

//        bool hasOD = await _context.OnDuties.AnyAsync(o =>
//            o.EmployeeId == empId &&
//            o.Status == "Approved" &&
//            o.FromDate.Date <= date &&
//            o.ToDate.Date >= date);

//        if (hasOD)
//            return false;

//        return true;
//    }





//}
#endregion


using DocumentFormat.OpenXml.Spreadsheet;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.EntityFrameworkCore;

public class AttendanceStatusService
{
    private readonly HRMSDbContext _context;

    public AttendanceStatusService(HRMSDbContext context)
    {
        _context = context;
    }

    #region Add mis condition after shivi optimised (Used Currently)

    public async Task<string> GetStatusAsync(Attendance att)
    {
        if (att == null)
            return "A";

        int empId = att.EmployeeId;
        DateTime workDate = att.ADate.Date;

        bool isIn = att.InTime.HasValue &&
             att.InTime.Value != TimeOnly.MinValue;

        bool isOut = att.OutTime.HasValue &&
                     att.OutTime.Value != TimeOnly.MinValue;
        //bool hasAttendance = isIn && isOut;
        bool hasAttendance = isIn && isOut;

        bool isMissingPunch =
            (isIn && !isOut) ||
            (!isIn && isOut);
        if (isMissingPunch)
            return "MIS";
        decimal workedHours = hasAttendance
            ? (decimal)(att.OutTime.Value - att.InTime.Value).TotalHours
            : 0;

        var emp = await _context.Employees
            .Include(e => e.EmploymentDetails)
            .FirstOrDefaultAsync(e => e.Id == empId);

        if (emp?.EmploymentDetails == null)
            return "A";

        int companyId = emp.EmploymentDetails.CompanyId;
        int locationId = emp.EmploymentDetails.LocationId;
        string empCode = emp.EmployeeCode ?? "";

        bool isHoliday = await _context.HolidayMasters.AnyAsync(h =>
            h.IsActive &&
            h.Ref_CompanyId == companyId &&
            h.Ref_LocationId == locationId &&
            workDate >= h.HolidayFromDate.Date &&
            workDate <= h.HolidayToDate.Date);

        bool isWeekOff = await _context.WeekOff.AnyAsync(w =>
            w.CompanyId == companyId &&
            w.LocationId == locationId &&
            workDate >= w.Fromdate.Date &&
            workDate <= w.Todate.Date &&
            (w.WeekOffDay1 == workDate.DayOfWeek.ToString() ||
             w.WeekOffDay2 == workDate.DayOfWeek.ToString()));


        bool isShiftOff = false;

        var shift = await _context.EmployeeShifts
            .Where(s => s.EmployeeId == empId &&
                        s.ShiftDate.Date == workDate)
            .Join(_context.ShiftMasters,
                  es => es.ShiftId,
                  sm => sm.ShiftId,
                  (es, sm) => sm)
            .FirstOrDefaultAsync();

        if (shift != null &&
            shift.StartTime == TimeSpan.Zero &&
            shift.EndTime == TimeSpan.Zero)
        {
            isShiftOff = true;
        }

        var penalty = await _context.Penalties
            .FirstOrDefaultAsync(p =>
                p.EmployeeId == empId &&
                p.PenaltyDate.Date == workDate &&
                p.PenaltyType == "Attendance");

        if (penalty != null)
        {
            var penaltyRule = await _context.AttendanceRule
                .Where(r =>
                    r.IsAbsent &&
                    r.IsActive &&
                    !r.IsDeleted)
                .Select(r => r.Status)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(penaltyRule))
                return penaltyRule;
        }

        var leave = await _context.LeaveApply
            .Where(l =>
                l.EmployeeID == empId &&
                l.ApprovalStatus == "Approved" &&
                workDate >= l.StartDate.Date &&
                workDate <= l.EndDate.Date)
            .Select(l => new { l.LeaveTypeID, l.DayType })
            .FirstOrDefaultAsync();

        if (leave != null && leave.DayType == "Full")
        {
            var leaveName = await _context.LookupDetails
                .Where(x => x.Id == leave.LeaveTypeID)
                .Select(x => x.DetailName)
                .FirstOrDefaultAsync();

            return leaveName ?? "L";
        }

        bool hasOD = await _context.OnDuties.AnyAsync(o =>
            o.EmployeeId == empId &&
            o.Status == "Approved" &&
            workDate >= o.FromDate.Date &&
            workDate <= o.ToDate.Date);

        if (hasOD && !isWeekOff && !isHoliday && !isShiftOff)
            return "OD";

        bool hasGatePass = await _context.GatePass.AnyAsync(g =>
            g.EmployeeId == empId &&
            g.GatePassDate.HasValue &&
            g.GatePassDate.Value.Date == workDate &&
            g.Status == "Approved");

        if (hasGatePass && hasAttendance)
            return "GP";

        if (!hasAttendance && (isWeekOff || isHoliday || isShiftOff))
        {
            bool prevLoss = await IsLossDay(empId, workDate.AddDays(-1));
            bool nextLoss = await IsLossDay(empId, workDate.AddDays(1));

            if (prevLoss && nextLoss)
                return "A";
        }


        if (isWeekOff || isShiftOff)
            return "WO";

        if (isHoliday)
            return "HLD";

        if (hasAttendance)
        {
            if (workedHours >= 6)
                return "P";

            if (workedHours >= 4)
                return "HLF";
        }

        return "A";
    }

    public List<Attendance> ProcessAttendanceBulk(
        List<Attendance> attendances,
        DateTime startDate,
        DateTime endDate,
        Dictionary<int, Employee> empDict,
        List<HolidayMaster> holidayList,
        List<WeekOff> weekOffList,
        Dictionary<(int, DateTime), EmployeeShift> shiftDict,
        Dictionary<int, List<LeaveApply>> leaveDict,
        Dictionary<int, List<OnDuty>> odDict,
        Dictionary<int, List<Penalty>> penaltyDict,
        double halfDayThresholdHours,
        double fullDayThresholdHours)
    {
        var now = DateTime.Now;

        var allDates = Enumerable.Range(0, (endDate - startDate).Days + 1)
            .Select(d => startDate.AddDays(d))
            .ToList();
        var existingSet = attendances
            .Select(a => (a.EmployeeId, a.ADate.Date))
            .ToHashSet();

        var missing = new List<Attendance>();

        foreach (var empId in empDict.Keys)
        {
            foreach (var date in allDates)
            {
                if (!existingSet.Contains((empId, date)))
                {
                    missing.Add(new Attendance
                    {
                        EmployeeId = empId,
                        ADate = date,
                        Status = "A",
                        InTime = null,
                        OutTime = null,
                        TotalWorkingHours = null,
                        CreatedBy = 0,
                        CreatedDate = now,
                    });
                }
            }
        }

        if (missing.Count > 0)
            attendances.AddRange(missing);


        var holidayGroups = holidayList
            .GroupBy(h => (h.Ref_CompanyId, h.Ref_LocationId))
            .ToDictionary(g => g.Key, g => g.ToList());

        var weekOffGroups = weekOffList
            .GroupBy(w => (w.CompanyId, w.LocationId))
            .ToDictionary(g => g.Key, g => g.ToList());


        foreach (var attendance in attendances)
        {
            if (!empDict.TryGetValue(attendance.EmployeeId, out var emp))
                continue;

            var empDetails = emp.EmploymentDetails;
            if (empDetails == null)
                continue;

            var date = attendance.ADate.Date;

            bool isIn =
                attendance.InTime.HasValue &&
                attendance.InTime.Value != TimeOnly.MinValue;

            bool isOut =
                attendance.OutTime.HasValue &&
                attendance.OutTime.Value != TimeOnly.MinValue;

            bool hasAttendance = isIn && isOut;

            bool isMissingPunch =
                (isIn && !isOut) ||
                (!isIn && isOut);
            // ✅ Working hours calculation
            if (hasAttendance)
            {
                if (attendance.InTime < attendance.OutTime)
                {
                    attendance.TotalWorkingHours =
                        TimeOnly.FromTimeSpan(attendance.OutTime.Value - attendance.InTime.Value);
                }
                else
                {
                    var duration = TimeSpan.FromHours(24)
                        - attendance.InTime.Value.ToTimeSpan()
                        + attendance.OutTime.Value.ToTimeSpan();

                    attendance.TotalWorkingHours = TimeOnly.FromTimeSpan(duration);
                }
            }

            double hours = attendance.TotalWorkingHours?.ToTimeSpan().TotalHours ?? 0;

            if (hours < 0)
                continue;
            // ✅ MISSING PUNCH
            if (isMissingPunch)
            {
                attendance.Status = "MIS";
                attendance.ModifiedDate = now;

                continue;
            }
            // ✅ Checks
            bool isHoliday = holidayGroups.TryGetValue((empDetails.CompanyId, empDetails.LocationId), out var empHolidays)
                && empHolidays.Any(h => date >= h.HolidayFromDate.Date && date <= h.HolidayToDate.Date);



            bool isWeekOff = weekOffGroups.TryGetValue((empDetails.CompanyId, empDetails.LocationId), out var empWeekOffs)
                && empWeekOffs.Any(w =>
                date >= w.Fromdate.Date &&
                date <= w.Todate.Date &&
                (w.WeekOffDay1 == date.DayOfWeek.ToString() ||
                 w.WeekOffDay2 == date.DayOfWeek.ToString()));

            bool isShiftOff = shiftDict.TryGetValue((attendance.EmployeeId, date), out var shift) &&
                              shift.Shift.StartTime == TimeSpan.Zero &&
                              shift.Shift.EndTime == TimeSpan.Zero;

            // ✅ Leave fetch
            LeaveApply leave = null;
            if (leaveDict.TryGetValue(attendance.EmployeeId, out var leaves))
            {
                leave = leaves.FirstOrDefault(l =>
                    date >= l.StartDate.Date && date <= l.EndDate.Date);
            }

            // ✅ OD fetch (IMPORTANT CHANGE)
            OnDuty od = null;
            if (odDict.TryGetValue(attendance.EmployeeId, out var odsList))
            {
                od = odsList.FirstOrDefault(o =>
                    date >= o.FromDate.Date && date <= o.ToDate.Date);
            }

            Penalty penaly = penaltyDict.TryGetValue(attendance.EmployeeId, out var penalties) ?
                penalties.FirstOrDefault(p => p.PenaltyDate.Date == date) : null;

            bool hasOD = od != null;

            string status;

            if (hasAttendance)
            {
                if (isHoliday)
                    status = "POH";
                else if (isWeekOff || isShiftOff)
                    status = "POW";
                else if (hasOD && leave != null)
                {
                    if (od.HalfDay == 1 && leave.DayType == "Half")
                        status = "HL-OD";

                    else if (od.HalfDay == 1 && leave.DayType == "Full")
                        status = "L";

                    else
                        status = "OD";

                }
                else if (hasOD)
                {
                    status = od.HalfDay == 1
                     ? (hours >= halfDayThresholdHours ? "OD-P" : "OD-A")
                     : "OD";
                }
                else if (leave != null)
                {
                    status = leave.DayType == "Half"
                    ? (hours >= halfDayThresholdHours ? "HL-P" : "HL-A")
                    : "POL";
                }
                else if (hours >= fullDayThresholdHours)
                    status = "P";
                else if (hours >= halfDayThresholdHours)
                    status = "HLF";
                else
                    status = "A";
            }
            else
            {
                if (hasOD && leave != null)
                {
                    if (od.HalfDay == 1 && leave.DayType == "Half")
                        status = "HL-OD";
                    else if (od.HalfDay == 1 && leave.DayType == "Full")
                        status = "L";
                    else
                        status = "OD";
                }
                else if (hasOD)
                    status = od.HalfDay == 1 ? "OD-A" : "OD";
                else if (leave != null)
                    status = leave.DayType == "Half" ? "HL-A" : "L";
                else if (isHoliday)
                    status = "HLD";
                else if (isWeekOff || isShiftOff)
                    status = "WO";
                else
                    status = "A";
            }

            if (penaly != null)
            {
                attendance.PenaltyApplied = true;

                if (penaly.PenaltyType == "FullDay")
                {
                    attendance.Penalty = 1.0;
                    status = "A";
                }
                else if (penaly.PenaltyType == "HalfDay")
                {
                    attendance.Penalty = 0.5;

                    if (status == "P") status = "HLF";
                    else if (status == "HLF") status = "A";
                    else if (status == "OD" || status == "OD-P") status = "OD-A";
                    else if (status == "POL") status = "L";
                    else if (status == "HL-P") status = "HL-A";
                    else if (status == "HL-OD") status = "HL-A";
                }
            }
            else
            {
                attendance.PenaltyApplied = false;
                attendance.Penalty = 0.0;
            }

            attendance.Status = status;
            attendance.ModifiedDate = now;
        }
        return attendances;
    }

    public List<Attendance> ApplySandwichPolicy(List<Attendance> attendances)
    {
        var grouped = attendances.GroupBy(a => a.EmployeeId);

        foreach (var empGroup in grouped)
        {
            var records = empGroup
                .OrderBy(a => a.ADate)
                .ToList();

            int n = records.Count;

            for (int i = 0; i < n; i++)
            {
                // Start must be Leave or Absent
                if (!IsLeaveOrAbsent(records[i].Status))
                    continue;

                int j = i + 1;

                // Collect continuous WO/HLD block
                while (j < n && IsSandwichCandidate(records[j].Status))
                {
                    j++;
                }

                // Now j is first non WO/HLD after block
                if (j < n && IsLeaveOrAbsent(records[j].Status))
                {
                    // ✅ Sandwich confirmed → convert entire block
                    for (int k = i + 1; k < j; k++)
                    {
                        if (records[k].SandwichApplied != true)
                        {
                            records[k].Status = "A";
                            records[k].SandwichApplied = true;
                        }
                    }

                    // Move i forward to skip processed block
                    i = j - 1;
                }
            }
        }

        return attendances;
    }
    private bool IsSandwichCandidate(string status)
    {
        return status == "WO" || status == "HLD";
    }

    private bool IsLeaveOrAbsent(string status)
    {
        return status == "L" || status == "A";
    }


    private async Task<bool> IsLossDay(int empId, DateTime date)
    {
        var att = await _context.Server_AttendanceData
            .FirstOrDefaultAsync(a =>
                a.EmployeeId == empId &&
                a.DateOffice.Date == date &&
                a.InTime.HasValue &&
                a.OutTime.HasValue);

        if (att != null &&
            (att.OutTime.Value - att.InTime.Value).TotalHours >= 4)
            return false;

        bool hasLeave = await _context.LeaveApply.AnyAsync(l =>
            l.ApprovalStatus == "Approved" &&
            l.StartDate.Date <= date &&
            l.EndDate.Date >= date);

        if (hasLeave)
            return false;

        bool hasGatePass = await _context.GatePass.AnyAsync(g =>
            g.EmployeeId == empId &&
            g.GatePassDate.HasValue &&
            g.GatePassDate.Value.Date == date &&
            g.Status == "Approved");

        if (hasGatePass)
            return false;

        bool hasOD = await _context.OnDuties.AnyAsync(o =>
            o.EmployeeId == empId &&
            o.Status == "Approved" &&
            o.FromDate.Date <= date &&
            o.ToDate.Date >= date);

        if (hasOD)
            return false;

        return true;
    }

  

 
    #endregion

}











