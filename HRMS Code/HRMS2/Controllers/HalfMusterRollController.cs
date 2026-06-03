using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class HalfMusterRollController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly AttendanceStatusService _statusService;

        public HalfMusterRollController(
            HRMSDbContext context,
            AttendanceStatusService statusService)
        {
            _context = context;
            _statusService = statusService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? month, int? year)
        {
            month ??= DateTime.Today.Month;
            year ??= DateTime.Today.Year;

            DateTime start = new(year.Value, month.Value, 1);
            DateTime end = start.AddMonths(1).AddDays(-1);
            int daysInMonth = DateTime.DaysInMonth(year.Value, month.Value);

            var employees = await _context.Employees
                .OrderBy(e => e.FirstName)
                .ToListAsync();

            var attendance = await _context.Attendance
                .Where(a => a.ADate >= start && a.ADate <= end)
                .ToListAsync();

            var vm = new HalfMusterRollVM
            {
                Month = month.Value,
                Year = year.Value,
                DaysInMonth = daysInMonth
            };

            foreach (var emp in employees)
            {
                var row = new HalfMusterRollRowVM
                {
                    EmpCode = emp.EmployeeCode,
                    EmpName = emp.GetFullName()
                };

                for (int day = 1; day <= daysInMonth; day++)
                {
                    DateTime date = new(year.Value, month.Value, day);

                    var att = attendance
                        .FirstOrDefault(a => a.EmployeeId == emp.Id &&
                                             a.ADate.Date == date.Date);

                    // string status = await _statusService.GetStatusAsync(att);
                    //row.DayStatus[day] = status;
                    string status = await GetHalfDayStatus(emp.Id, date, att);
                    row.DayStatus[day] = status;
                }

                vm.Rows.Add(row);
            }

            return View(vm);
        }

        private async Task<string> GetHalfDayStatus(
        int empId,
        DateTime workDate,
        Attendance att)
        {
            //  Get Main Status (Holiday, Leave, WO, etc.)
            string mainStatus = await _statusService.GetStatusAsync(att);

            //  If full-day special status → return directly
            if (mainStatus == "WO" ||
                mainStatus == "HLD" ||
                mainStatus == "SICK" ||
                mainStatus == "EARN")
            {
                return mainStatus;
            }

            // If no attendance at all
            if (att == null ||
                !att.InTime.HasValue ||
                !att.OutTime.HasValue)
            {
                return "A1/A2";
            }

            //  Get employee shift for that date
            var shift = await _context.EmployeeShifts
                .Where(s => s.EmployeeId == empId &&
                            s.ShiftDate.Date == workDate.Date)
                .Join(_context.ShiftMasters,
                      es => es.ShiftId,
                      sm => sm.ShiftId,
                      (es, sm) => sm)
                .FirstOrDefaultAsync();

            if (shift == null)
                return "P1/P2";

            TimeSpan shiftStart = shift.StartTime;
            TimeSpan shiftEnd = shift.EndTime;

            if (shiftStart == TimeSpan.Zero &&
                shiftEnd == TimeSpan.Zero)
            {
                return "WO";
            }

            // Calculate midpoint
            TimeSpan halfDuration =
                TimeSpan.FromTicks((shiftEnd - shiftStart).Ticks / 2);

            TimeSpan midTime = shiftStart + halfDuration;

            TimeSpan inTime = att.InTime.Value.ToTimeSpan();
            TimeSpan outTime = att.OutTime.Value.ToTimeSpan();

            // Full day present
            if (inTime <= shiftStart && outTime >= shiftEnd)
                return "P1/P2";

            // First half present
            if (inTime <= shiftStart && outTime >= midTime)
                return "P1/A2";

            //  Second half present
            if (inTime >= midTime && outTime >= shiftEnd)
                return "A1/P2";

            //If worked enough hours but not exact timing
            double totalShiftHours = (shiftEnd - shiftStart).TotalHours;
            double workedHours = (outTime - inTime).TotalHours;

            if (workedHours >= totalShiftHours * 0.75)
                return "P1/P2";

            if (workedHours >= totalShiftHours * 0.4)
                return "P1/A2";

            return "A1/A2";
        }
    }
}