using HRMS2.Data;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class MusterRollController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly AttendanceStatusService _statusService;

        public MusterRollController(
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
            DateOnly startDateOnly = DateOnly.FromDateTime(start);

            var employees = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .Where(e =>
                    e.EmploymentDetails == null ||
                    e.EmploymentDetails.LastWorkingDate == null ||
                    e.EmploymentDetails.LastWorkingDate >= startDateOnly)
                .OrderBy(e => e.FirstName)
                .ToListAsync();

            var attendance = await _context.Attendance
                .Where(a => a.ADate >= start && a.ADate <= end)
                .ToListAsync();

            var statusLookup = new Dictionary<(int, DateTime), string>();

            foreach (var att in attendance)
            {
                var key = (att.EmployeeId, att.ADate.Date);

                if (!statusLookup.ContainsKey(key))
                {
                    statusLookup[key] = await _statusService.GetStatusAsync(att);
                }
            }

            var vm = new MusterRollVM
            {
                Month = month.Value,
                Year = year.Value,
                DaysInMonth = daysInMonth
            };

            foreach (var emp in employees)
            {
                var row = new MusterRollRowVM
                {
                    EmpCode = emp.EmployeeCode,
                    EmpName = emp.GetFullName(),
                    Department = emp.EmploymentDetails?.Department?.DepartmentName
                };

                decimal totalPayDays = 0;

                for (int day = 1; day <= daysInMonth; day++)
                {
                    DateTime date = new(year.Value, month.Value, day);

                    statusLookup.TryGetValue(
       (emp.Id, date),
       out var status);
                    status ??= "";
                    row.DayStatus[day] = status;

                    if (!IsAbsentStatus(status))
                        totalPayDays += GetStatusValue(status);
                }

                row.TotalPayDays = totalPayDays;
                vm.Rows.Add(row);
            }

            return View(vm);
        }

        private static decimal GetStatusValue(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return 0m;

            status = status.Trim().ToUpper();

            // Half day
            if (status.StartsWith("H-") || status == "HLF")
                return 0.5m;

            return 1m;
        }

        private static bool IsAbsentStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return true;

            status = status.Trim().ToUpper();

            return
                status == "A" ||
                status == "AB" ||
                status == "H-AB" ||
                status == "MIS" ||
                status == "LWP" ||
                status == "H-LWP" ||
                status.EndsWith("/A");
        }
    }
}
