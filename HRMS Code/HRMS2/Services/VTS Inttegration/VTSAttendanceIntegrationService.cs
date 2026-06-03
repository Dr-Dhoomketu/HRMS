using DocumentFormat.OpenXml.InkML;
using HRMS2.Data;
using HRMS2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;

namespace HRMS2.Services
{
    public class VTSAttendanceIntegrationService
    {
        private readonly HRMSDbContext _db;
        private readonly ClientDbContext _clientContext;
        private readonly IGraceService _graceService;
        private readonly AttendanceStatusService _attendanceService;

        public VTSAttendanceIntegrationService(
            HRMSDbContext db,
            ClientDbContext clientContext,
            IGraceService graceService,
            AttendanceStatusService attendanceService
            )
        {
            _db = db;
            _clientContext = clientContext;
            _graceService = graceService;
            _attendanceService = attendanceService;
        }
        #region Attendance Sync
        
        public async Task SyncAttendanceDataAsync(DateTime startDate, DateTime endDate)
        {
            // Attendance integration from SQL Server DB
            // Database : SmartOfficedb
            // Table    : Attendancerowpunch

            endDate = endDate.Date.AddDays(1).AddSeconds(-1);

            var clientData = await _clientContext.Attendancerowpunch
                .Where(x => x.LogDate >= startDate.Date
                         && x.LogDate <= endDate)
                .OrderBy(x => x.LogDate)
                .ToListAsync();

            if (!clientData.Any())
                return;

            var existingData = await _db.Attendance
                .Where(x => x.ADate >= startDate && x.ADate <= endDate)
                .ToListAsync();

            var existingDict = existingData
      .GroupBy(x => $"{x.EmployeeId}_{x.ADate:yyyyMMdd}")
      .ToDictionary(g => g.Key, g => g.First());

            var empCodes = await _db.Employees
     .Where(x => !string.IsNullOrEmpty(x.EmployeeCode))
     .ToDictionaryAsync(
         x => x.EmployeeCode
                 .Replace("/", "")
                 .Trim()
                 .ToUpper(),
         x => x.Id);

            var newData = new List<Attendance>();

            // Group punch data employee/date wise
            var groupedData = clientData
                .GroupBy(x => new
                {
                    x.UserId,
                    Date = x.LogDate.Date
                });

            foreach (var group in groupedData)
            {
                string employeeCode = group.Key.UserId?.Trim().ToUpper();

                if (string.IsNullOrEmpty(employeeCode))
                    continue;

                if (!empCodes.TryGetValue(employeeCode, out int empId))
                {
                    Console.WriteLine($"Employee code not found : {employeeCode}");
                    continue;
                }
            

                string key = $"{empId}_{group.Key.Date:yyyyMMdd}";

                var inPunch = group
       .Where(x => !string.IsNullOrEmpty(x.Direction) &&
              x.Direction.Trim().ToUpper() == "IN")
       .OrderBy(x => x.LogDate)
       .FirstOrDefault();

                var outPunch = group
                    .Where(x => !string.IsNullOrEmpty(x.Direction) &&
                           x.Direction.Trim().ToUpper() == "OUT")
                    .OrderByDescending(x => x.LogDate)
                    .FirstOrDefault();

                TimeOnly? inTime = null;
                TimeOnly? outTime = null;

                if (inPunch != null)
                    inTime = TimeOnly.FromDateTime(inPunch.LogDate);

                if (outPunch != null)
                    outTime = TimeOnly.FromDateTime(outPunch.LogDate);

                string status = "P";

                if (inTime == null && outTime == null)
                    status = "A";

                if (existingDict.TryGetValue(key, out var existingRecord))
                {
                    existingRecord.InTime = inTime;
                    existingRecord.OutTime = outTime;
                    existingRecord.Status = status;
                    existingRecord.ModifiedBy = 0;
                    existingRecord.ModifiedDate = DateTime.Now;
                }
                else
                {
                    newData.Add(new Attendance
                    {
                        EmployeeId = empId,
                        ADate = group.Key.Date,
                        InTime = inTime,
                        OutTime = outTime,
                        Status = status,
                        CreatedBy = 0,
                        CreatedDate = DateTime.Now
                    });
                }

                // Grace Logic
                if (group.Key.Date == DateTime.Now.Date)
                {
                    await _graceService.EvaluateGraceInTime(
                        group.Key.UserId,
                        DateOnly.FromDateTime(group.Key.Date),
                        null);

                    await _graceService.EvaluateGraceOutTime(
                        group.Key.UserId,
                        DateOnly.FromDateTime(group.Key.Date),
                        null);
                }
            }

            if (newData.Any())
                await _db.Attendance.AddRangeAsync(newData);

            await _db.SaveChangesAsync();

            // Remaining attendance processing logic same
            var allAttendance = await _db.Attendance
                .Where(x => x.ADate >= startDate && x.ADate <= endDate)
                .ToListAsync();

            var empDict = await _db.Employees
                .Include(e => e.EmploymentDetails)
                .ToDictionaryAsync(e => e.Id);

            var holidayList = await _db.HolidayMasters
                .Where(h => h.IsActive &&
                       h.HolidayFromDate <= endDate &&
                       h.HolidayToDate >= startDate)
                .ToListAsync();

            var weekOffList = await _db.WeekOff
                .Where(w => w.Fromdate <= endDate &&
                       w.Todate >= startDate)
                .ToListAsync();

            var shiftList = await _db.EmployeeShifts
                .Where(s => s.ShiftDate >= startDate &&
                       s.ShiftDate <= endDate)
                .Include(s => s.Shift)
                .ToListAsync();

            var shiftDict = shiftList
                .ToDictionary(s => (s.EmployeeId, s.ShiftDate.Date));

            var leaveList = await _db.LeaveApply
                .Where(l => l.StartDate <= endDate &&
                       l.EndDate >= startDate)
                .ToListAsync();

            var leaveDict = leaveList
                .GroupBy(l => l.EmployeeID)
                .ToDictionary(g => g.Key, g => g.ToList());

            var odList = await _db.OnDuties
                .Where(o => o.FromDate <= endDate &&
                       o.ToDate >= startDate)
                .ToListAsync();

            var odDict = odList
                .GroupBy(o => o.EmployeeId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var penaltyList = _db.Penalties
                .Where(p => p.PenaltyDate >= startDate &&
                       p.PenaltyDate <= endDate &&
                       p.PenaltyType == "Attendance")
                .ToList();

            var penaltyDict = penaltyList
                .GroupBy(x => x.EmployeeId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var processed = _attendanceService.ProcessAttendanceBulk(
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

            var newRecords = processed
                .Where(x => x.Id == 0)
                .ToList();

            if (newRecords.Any())
            {
                await _db.Attendance.AddRangeAsync(newRecords);
            }

            await _db.SaveChangesAsync();
        }
      
        //public async Task SyncAttendanceDataAsync(DateTime startDate, DateTime endDate)
        //{
        //    // Load client data
        //    var clientData = await _clientContext.A_EmployeeAttendance_AGRO
        //        .Where(x => x.dateoffice >= startDate && x.dateoffice <= endDate)
        //        .ToListAsync();

        //    if (!clientData.Any())
        //        return;

        //    var existingData = await _db.Attendance.Where(x => x.ADate >= startDate && x.ADate <= endDate).ToListAsync();
        //    var existingDict = existingData.ToDictionary(x => $"{x.EmployeeId}_{x.ADate:yyyyMMdd}");

        //    var empCodes = await _db.Employees.ToDictionaryAsync(x => x.EmployeeCode, x => x.Id);

        //    var newData = new List<Attendance>();

        //    foreach (var row in clientData)
        //    {
        //        if (!empCodes.TryGetValue(row.paycode, out int empId))
        //            continue;

        //        string key = $"{empId}_{row.dateoffice:yyyyMMdd}";

        //        var inTime = row.in1.HasValue ? TimeOnly.FromTimeSpan(row.in1.Value.TimeOfDay) : (TimeOnly?)null;

        //        var outTime = row.out2.HasValue ? TimeOnly.FromTimeSpan(row.out2.Value.TimeOfDay) : (TimeOnly?)null;

        //        if (existingDict.TryGetValue(key, out var existingRecord))
        //        {
        //            existingRecord.Status = row.status;
        //            existingRecord.InTime = inTime;
        //            existingRecord.OutTime = outTime;
        //            existingRecord.ModifiedBy = 0;
        //            existingRecord.ModifiedDate = DateTime.Now;
        //        }
        //        else
        //        {
        //            newData.Add(new Attendance
        //            {
        //                EmployeeId = empId,
        //                ADate = row.dateoffice.Date,
        //                Status = row.status,
        //                InTime = inTime,
        //                OutTime = outTime,
        //                CreatedBy = 0,
        //                CreatedDate = DateTime.Now
        //            });
        //        }
        //        // Grace logic
        //        if (row.dateoffice.Date == DateTime.Now.Date)
        //        {
        //            if (row.in1?.TimeOfDay != null)
        //                await _graceService.EvaluateGraceInTime(row.paycode, DateOnly.FromDateTime(row.dateoffice.Date), null);

        //            if (row.out2?.TimeOfDay != null)
        //                await _graceService.EvaluateGraceOutTime(row.paycode, DateOnly.FromDateTime(row.dateoffice.Date), null);
        //        }
        //    }

        //    if (newData.Any())
        //        await _db.Attendance.AddRangeAsync(newData);

        //    await _db.SaveChangesAsync();


        //    var allAttendance = await _db.Attendance
        //        .Where(x => x.ADate >= startDate && x.ADate <= endDate)
        //        .ToListAsync();

        //    var empDict = await _db.Employees
        //        .Include(e => e.EmploymentDetails)
        //        .ToDictionaryAsync(e => e.Id);

        //    var holidayList = await _db.HolidayMasters.Where(h => h.IsActive && h.HolidayFromDate <= endDate && h.HolidayToDate >= startDate).ToListAsync();
        //    var weekOffList = await _db.WeekOff.Where(w => w.Fromdate <= endDate && w.Todate >= startDate).ToListAsync();

        //    var shiftList = await _db.EmployeeShifts
        //        .Where(s => s.ShiftDate >= startDate && s.ShiftDate <= endDate)
        //        .Include(s => s.Shift)
        //        .ToListAsync();

        //    var shiftDict = shiftList
        //        .ToDictionary(s => (s.EmployeeId, s.ShiftDate.Date));

        //    var leaveList = await _db.LeaveApply
        //        .Where(l => l.StartDate <= endDate && l.EndDate >= startDate)
        //        .ToListAsync();

        //    var leaveDict = leaveList
        //        .GroupBy(l => l.EmployeeID)
        //        .ToDictionary(g => g.Key, g => g.ToList());

        //    var odList = await _db.OnDuties
        //        .Where(o => o.FromDate <= endDate && o.ToDate >= startDate)
        //        .ToListAsync();

        //    var odDict = odList
        //        .GroupBy(o => o.EmployeeId)
        //        .ToDictionary(g => g.Key, g => g.ToList());


        //    var penaltyList = _db.Penalties
        //        .Where(p => p.PenaltyDate >= startDate && p.PenaltyDate <= endDate && p.PenaltyType == "Attendance")
        //        .ToList();

        //    var penaltyDict = penaltyList.GroupBy(x => x.EmployeeId)
        //        .ToDictionary(g => g.Key, g => g.ToList());


        //    var processed = _attendanceService.ProcessAttendanceBulk(
        //        allAttendance,
        //        startDate,
        //        endDate,
        //        empDict,
        //        holidayList,
        //        weekOffList,
        //        shiftDict,
        //        leaveDict,
        //        odDict,
        //        penaltyDict,
        //        halfDayThresholdHours: 4,
        //        fullDayThresholdHours: 8
        //    );
        //    var newRecords = processed.Where(x => x.Id == 0).ToList();

        //    if (newRecords.Any())
        //    {
        //        await _db.Attendance.AddRangeAsync(newRecords);
        //    }

        //    await _db.SaveChangesAsync();
        //}
        #endregion
        public async Task InsertLocalAttendanceFromServerAsync(DateTime? fromDate, DateTime? toDate)
        {
            var serverData = await _db.Server_AttendanceData
                .Where(x =>
                    (!fromDate.HasValue || x.DateOffice >= fromDate.Value) &&
                    (!toDate.HasValue || x.DateOffice <= toDate.Value))
                .ToListAsync();

            foreach (var record in serverData)
            {
                bool exists = await _db.Local_AttendanceData
                    .AnyAsync(x =>
                        x.EmployeeId == record.EmployeeId &&
                        x.DateOffice == record.DateOffice);

                if (exists)
                    continue;

                _db.Local_AttendanceData.Add(new LocalAttendanceData
                {
                    EmployeeId = record.EmployeeId,
                    DateOffice = record.DateOffice,
                    InTime = record.InTime,
                    OutTime = record.OutTime,
                    Status = record.Status
                });
            }

            await _db.SaveChangesAsync();
        }
    }
}
