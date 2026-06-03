using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class AttendanceRegisterController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly AttendanceStatusService _statusService;
        private readonly UserAccessHelper _userAccessHelper;

        public AttendanceRegisterController(
            HRMSDbContext context,
            AttendanceStatusService statusService,
            UserAccessHelper userAccessHelper)
        {
            _context = context;
            _statusService = statusService;
            _userAccessHelper = userAccessHelper;
        }

        // ================= GET =================
        [HttpGet]
        public async Task<IActionResult> Index(
            int? month,
            int? year,
            string? department,
            string? empCode)
        {
            month ??= DateTime.Today.Month;
            year ??= DateTime.Today.Year;

            await LoadEmployeesAsync();
            await LoadDepartmentsAsync();

            var model = new AttendanceRegisterVM
            {
                Month = month.Value,
                Year = year.Value,
                Department = department,
                SelectedEmpCode = empCode
            };

            model.Register = await GetAttendanceRegister(model);

            return View(model);
        }

        // ================= CORE =================
        private async Task<List<EmployeeAttendanceVM>> GetAttendanceRegister(AttendanceRegisterVM model)
        {
            DateTime start = new(model.Year, model.Month, 1);
            DateTime end = start.AddMonths(1).AddDays(-1);
            int daysInMonth = DateTime.DaysInMonth(model.Year, model.Month);
            DateOnly startDateOnly = DateOnly.FromDateTime(start);


            var employees = await _context.Employees
             .Include(e => e.EmploymentDetails)
.Where(e =>
    e.EmploymentDetails == null ||
    e.EmploymentDetails.LastWorkingDate == null ||
    e.EmploymentDetails.LastWorkingDate >= startDateOnly
)
                .OrderBy(e => e.FirstName)
                .ToListAsync();


            var attendance = await _context.Attendance
                .Where(a => a.ADate.Date >= start.Date &&
                            a.ADate.Date <= end.Date)
                .ToListAsync();


            var attendanceLookup = attendance
                .GroupBy(a => (a.EmployeeId, a.ADate.Date))
                .ToDictionary(g => g.Key, g => g.First());


            var statusLookup = attendance
                .GroupBy(a => (a.EmployeeId, a.ADate.Date))
                .ToDictionary(
                    g => g.Key,
                    g => g.First().Status ?? ""
                );
            foreach (var att in attendance)
            {
                var key = (att.EmployeeId, att.ADate.Date);
                if (!statusLookup.ContainsKey(key))
                {
                    statusLookup[key] = await _statusService.GetStatusAsync(att);
                }
            }

            List<EmployeeAttendanceVM> result = new();

            foreach (var emp in employees)
            {
                var vm = new EmployeeAttendanceVM
                {
                    EmpCode = emp.EmployeeCode,
                    EmpName = $"{emp.FirstName} {emp.LastName}",
                    Days = new Dictionary<int, AttendanceDayVM>(),
                    StatusCounts = new Dictionary<string, decimal>()
                };

                decimal total = 0;

                for (int day = 1; day <= daysInMonth; day++)
                {
                    DateTime date = new(model.Year, model.Month, day);

                    attendanceLookup.TryGetValue((emp.Id, date), out var att);
                    statusLookup.TryGetValue((emp.Id, date), out var status);

                    status ??= "";

                    vm.Days[day] = new AttendanceDayVM
                    {
                        InTime = att?.InTime,
                        OutTime = att?.OutTime,
                        Status = status
                    };

                    decimal value = GetStatusValue(status);

                    if (!string.IsNullOrEmpty(status))
                    {
                        if (!vm.StatusCounts.ContainsKey(status))
                            vm.StatusCounts[status] = 0;

                        vm.StatusCounts[status] += value;
                    }


                    if (!IsAbsentStatus(status))
                        total += value;
                }

                vm.Total = total;
                result.Add(vm);
            }

            return result;
        }

        private static string NormalizeStatus(string status)
        {
            return string.IsNullOrWhiteSpace(status)
                ? ""
                : status.Trim().ToUpper();
        }

        private static decimal GetStatusValue(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return 0m;

            status = status.Trim().ToUpper();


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



        private async Task LoadEmployeesAsync()
        {
            ViewBag.Employees = await _context.Employees
       .Include(e => e.EmploymentDetails)
.Where(e =>
    e.EmploymentDetails == null ||
    e.EmploymentDetails.LastWorkingDate == null
)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.FirstName} {e.LastName} ({e.EmployeeCode})"
                })
                .ToListAsync();
        }

        private async Task LoadDepartmentsAsync()
        {
            ViewBag.Departments = await _context.DepartmentMasters
                .Select(d => d.DepartmentName)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }
    }
}
