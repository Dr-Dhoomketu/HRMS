using HRMS2.Data;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    public class AttendanceViewController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly AttendanceStatusService _statusService;

        public AttendanceViewController(
            HRMSDbContext context,
            AttendanceStatusService statusService)
        {
            _context = context;
            _statusService = statusService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new AttendanceFilterVM
            {
                Month = DateTime.Today.Month,
                Year = DateTime.Today.Year
            };

            await LoadEmployeesAsync(model);

            return View(model);
        }

        // ================= POST =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AttendanceFilterVM model)
        {
            await LoadEmployeesAsync(model);

            int empId = await _context.Employees
                .Where(x => x.EmployeeCode == model.SelectedEmpCode)
                .Select(x => x.Id)
                .FirstOrDefaultAsync();

            // 🔹 SERVER DATA
            var serverData = await _context.Attendance
                .Include(x => x.Employee)
                .Where(x =>
                    x.EmployeeId == empId &&
                    x.ADate.Month == model.Month &&
                    x.ADate.Year == model.Year)
                .ToListAsync();

            // 🔹 ATTENDANCE DATA
            var attendanceData = await _context.Attendance
                .Include(a => a.Employee)
                .Where(a =>
                    a.EmployeeId == empId &&
                    a.ADate.Month == model.Month &&
                    a.ADate.Year == model.Year)
                .ToListAsync();

            model.Results = new List<AttendanceResultVM>();

            // 🔥 MERGE BOTH DATA (IMPORTANT)
            var allDates = serverData
                .Select(x => x.ADate.Date)
                .Union(attendanceData.Select(x => x.ADate.Date))
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            foreach (var date in allDates)
            {
                var server = serverData.FirstOrDefault(x =>
                    x.ADate.Date == date);

                var att = attendanceData.FirstOrDefault(x =>
                    x.ADate.Date == date);

                // 🔹 SHIFT (COMMON FOR BOTH)
                var shiftInfo = await GetShift(empId, date);

                model.Results.Add(new AttendanceResultVM
                {
                    Id = server?.Id ?? att?.Id ?? 0,

                    EmpCode = server?.Employee?.EmployeeCode ?? att?.Employee?.EmployeeCode,
                    EmpName = server?.Employee?.GetFullName() ?? att?.Employee?.GetFullName(),
                    DateOffice = date,

                    // ✅ PRIORITY: SERVER → ATTENDANCE
                    InTime = server?.InTime.HasValue == true
    ? server.InTime.Value
    : att?.InTime,

                    OutTime = server?.OutTime.HasValue == true
    ? server.OutTime.Value
    : att?.OutTime,

                    Status = !string.IsNullOrEmpty(server?.Status)
                        ? server.Status
                        : att?.Status,

                    // SHIFT ALWAYS
                    ShiftName = shiftInfo.ShiftName ?? "-",
                    ShiftStartTime = shiftInfo.StartTime,
                    ShiftEndTime = shiftInfo.EndTime,

                    TotalWorkingHours = att?.TotalWorkingHours,
                    OvertimeHours = att?.OvertimeHours

                });
            }

            ViewBag.Employees = model.EmployeeList;
            return View(model);
        }
        private async Task<(string? ShiftName, TimeSpan? StartTime, TimeSpan? EndTime)> GetShift(int empId, DateTime date)
        {
            var shift = await (
                from es in _context.EmployeeShifts
                join sm in _context.ShiftMasters
                    on es.ShiftId equals sm.ShiftId
                where es.EmployeeId == empId
                      && es.ShiftDate >= date
                      && es.ShiftDate < date.AddDays(1)
                select new
                {
                    sm.ShiftName,
                    sm.StartTime,
                    sm.EndTime
                }
            ).FirstOrDefaultAsync();

            return (shift?.ShiftName, shift?.StartTime, shift?.EndTime);
        }


        private async Task LoadEmployeesAsync(AttendanceFilterVM model)
        {
            string role =
                User.FindFirst(ClaimTypes.Role)?.Value
                ?? User.FindFirst("RoleName")?.Value
                ?? "";

            string empCode = User.FindFirst("EmpCode")?.Value ?? "";
            int companyId = int.Parse(User.FindFirst("CompanyId")?.Value ?? "0");
            int locationId = int.Parse(User.FindFirst("LocationId")?.Value ?? "0");

            model.EmployeeList = new List<SelectListItem>();

            if (role == "Employee")
            {
                var emp = await _context.Employees
                    .Where(x => x.EmployeeCode == empCode)
                    .Select(x => new SelectListItem
                    {
                        Value = x.EmployeeCode,
                        Text = $"{x.FirstName} {x.LastName} ({x.EmployeeCode})"
                    })
                    .FirstOrDefaultAsync();

                if (emp != null)
                {
                    model.EmployeeList.Add(emp);
                    model.SelectedEmpCode = emp.Value;
                }
            }

            // ===== SUPERVISOR / MANAGER =====
            else if (role == "Supervisor" || role == "Manager" || role == "HOD")
            {
                model.EmployeeList = await _context.Employees
                   .Include(x => x.EmploymentDetails)
.Where(x =>
    x.EmploymentDetails != null &&
    (
        x.EmploymentDetails.ReportingManagerId == _context.Employees
            .Where(e => e.EmployeeCode == empCode)
            .Select(e => e.Id)
            .FirstOrDefault()
        ||
        x.EmploymentDetails.HODId == _context.Employees
            .Where(e => e.EmployeeCode == empCode)
            .Select(e => e.Id)
            .FirstOrDefault()
    )
)
                    .Select(x => new SelectListItem
                    {
                        Value = x.EmployeeCode,
                        Text = $"{x.FirstName} {x.LastName} ({x.EmployeeCode})"
                    })
                    .ToListAsync();
            }

            // ===== HR ROLES =====
            else if (role.StartsWith("HR"))
            {
                bool isGlobal = await _context.LocationMasters
                    .Where(x => x.LocationId == locationId)
                    .Select(x => x.IsGlobal)
                    .FirstOrDefaultAsync();

                model.EmployeeList = await _context.Employees
                   .Include(x => x.EmploymentDetails)
                     .Where(x => x.EmploymentDetails != null && x.EmploymentDetails.CompanyId == companyId &&
                     (isGlobal || x.EmploymentDetails.LocationId == locationId))
                    .Select(x => new SelectListItem
                    {
                        Value = x.EmployeeCode,
                        Text = $"{x.FirstName} {x.LastName} ({x.EmployeeCode})"
                    })
                    .ToListAsync();
            }

            // ===== ADMIN / SUPER ADMIN =====
            else if (role == "Admin" || role == "Super Admin")
            {
                model.EmployeeList = await _context.Employees
                    .Select(x => new SelectListItem
                    {
                        Value = x.EmployeeCode,
                        Text = $"{x.FirstName} {x.LastName} ({x.EmployeeCode})"
                    })
                    .ToListAsync();
            }

            // 🔁 REQUIRED for Select2 view
            ViewBag.Employees = model.EmployeeList;
        }
    }
}
