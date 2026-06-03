using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class LocalAttendanceReportController : Controller
    {
        private readonly HRMSDbContext _context;

        public LocalAttendanceReportController(HRMSDbContext context)
        {
            _context = context;
        }

        // ===============================
        // LIST PAGE (GET)
        // ===============================
        public IActionResult Index(
            string empCode,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var data = _context.Local_AttendanceData.AsQueryable();

            // ===============================
            // EMPLOYEE SEARCH (IGNORE DATES)
            // ===============================
            if (!string.IsNullOrWhiteSpace(empCode))
            {
                data = data.Where(x => x.Employee.EmployeeCode == empCode);
            }
            else
            {
                // ===============================
                // DATE FILTER ONLY IF NO EMP CODE
                // ===============================
                if (fromDate.HasValue)
                    data = data.Where(x => x.DateOffice >= fromDate.Value.Date);

                if (toDate.HasValue)
                    data = data.Where(x => x.DateOffice <= toDate.Value.Date);
            }

            var result = data
                .OrderByDescending(x => x.DateOffice)
                .ToList();

            return View(result);
        }

        // ===============================
        // UPDATE LOCAL ATTENDANCE (POST)
        // ===============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateLocalAttendance(
            DateTime? fromDate,
            DateTime? toDate)
        {
            var query = _context.Server_AttendanceData.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(x => x.DateOffice >= fromDate.Value.Date);

            if (toDate.HasValue)
                query = query.Where(x => x.DateOffice <= toDate.Value.Date);

            var serverRows = await query.ToListAsync();

            foreach (var server in serverRows)
            {
                DateTime date = server.DateOffice.Date;
                string finalStatus;

                bool isOD = await _context.OnDuties.AnyAsync(x =>
                    x.EmployeeId == server.EmployeeId &&
                    x.Status == "Approved" &&
                    date >= x.FromDate.Date &&
                    date <= x.ToDate.Date);

                if (isOD)
                    finalStatus = "OD";
                else if (server.Holiday_Value == 1)
                    finalStatus = "H";
                else if (server.LeaveValue == 1)
                    finalStatus = "L";
                else if (server.InTime.HasValue && server.OutTime.HasValue)
                    finalStatus = "P";
                else if (server.InTime.HasValue)
                    finalStatus = "MIS";
                else
                    finalStatus = "A";

                var local = await _context.Local_AttendanceData
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeId == server.EmployeeId &&
                        x.DateOffice == server.DateOffice);

                if (local != null)
                {
                    local.InTime = server.InTime;
                    local.OutTime = server.OutTime;
                    local.Status = finalStatus;
                    local.SyncedDate = DateTime.Now;
                }
                else
                {
                    _context.Local_AttendanceData.Add(new LocalAttendanceData
                    {
                       EmployeeId = server.EmployeeId,
                        DateOffice = server.DateOffice,
                        InTime = server.InTime,
                        OutTime = server.OutTime,
                        Status = finalStatus,
                        SyncedDate = DateTime.Now
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["msg"] = "Local attendance updated successfully!";
            return RedirectToAction(nameof(Index));
        }


        // ===============================
        // LOAD ATTENDANCE FOR AJAX (GET)
        // ===============================
        [HttpGet]
        public IActionResult LoadAttendanceJson(
            string attType,
            string empCode,
            DateTime? fromDate,
            DateTime? toDate)
        {
            if (string.IsNullOrWhiteSpace(empCode))
                return Json(new { success = false, message = "Employee code missing" });

            var query = _context.Local_AttendanceData
                .Where(x => x.Employee.EmployeeCode == empCode);

            if (fromDate.HasValue)
                query = query.Where(x => x.DateOffice >= fromDate.Value.Date);

            if (toDate.HasValue)
                query = query.Where(x => x.DateOffice <= toDate.Value.Date);

            var result = query
                .OrderBy(x => x.DateOffice)
                .Take(5)
                .Select(x => new
                {
                    date = x.DateOffice.ToString("dd-MM-yyyy"),
                    inTime = x.InTime.HasValue
                        ? x.InTime.Value.ToString(@"hh\:mm")
                        : "",
                    outTime = x.OutTime.HasValue
                        ? x.OutTime.Value.ToString(@"hh\:mm")
                        : ""
                })
                .ToList();

            return Json(new { success = true, data = result });
        }


    }
}
