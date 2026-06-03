

////using HRMS2.Data;
////using HRMS2.Models;
////using Microsoft.AspNetCore.Mvc;
////using Microsoft.EntityFrameworkCore;
////using System;
////using System.Linq;

////namespace HRMS2.Controllers
////{
////    public class AttendanceReportController : Controller
////    {
////        private readonly HRMSDbContext _context;

////        public AttendanceReportController(HRMSDbContext context)
////        {
////            _context = context;
////        }

////        public IActionResult Index(DateTime? fromDate, DateTime? toDate)
////        {
////            // Start query
////            var data = _context.Server_AttendanceData.AsQueryable();

////            // ✅ Use safe SQL-compatible date comparison (works for datetime2(7))
////            if (fromDate.HasValue && toDate.HasValue)
////            {
////                DateTime from = fromDate.Value.Date;
////                DateTime to = toDate.Value.Date.AddDays(1).AddTicks(-1);

////                data = data.Where(x =>
////                    x.DateOffice >= from &&
////                    x.DateOffice <= to);
////            }
////            else if (fromDate.HasValue)
////            {
////                DateTime from = fromDate.Value.Date;
////                data = data.Where(x => x.DateOffice >= from);
////            }
////            else if (toDate.HasValue)
////            {
////                DateTime to = toDate.Value.Date.AddDays(1).AddTicks(-1);
////                data = data.Where(x => x.DateOffice <= to);
////            }

////            // ✅ Optional: Only show Present/Absent records
////            //data = data.Where(x => x.Status == "P" || x.Status == "A");
////            data = data.Where(x => x.PresentValue == "1" || x.AbsentValue == "1");

////            // ✅ Sort and limit for performance
////            var result = data
////                .OrderByDescending(x => x.DateOffice)
////                .Take(1000)
////                .ToList();

////            return View(result);
////        }




////    }
////}




//using HRMS2.Data;
//using HRMS2.Services;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//public class AttendanceReportController : Controller
//{
//    private readonly HRMSDbContext _context;
//    private readonly AttendanceIntegrationService _syncService;

//    public AttendanceReportController(HRMSDbContext context, AttendanceIntegrationService syncService)
//    {
//        _context = context;
//        _syncService = syncService;
//    }

//    //public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? sync)
//    //{
//    //    if (sync == 1)  // Sync button clicked
//    //    {
//    //        await _syncService.SyncAttendanceDataAsync(fromDate, toDate);
//    //        TempData["msg"] = "Attendance synced successfully!";
//    //        return RedirectToAction("Index");
//    //    }

//    //    // Load report data (optional)
//    //    var data = await _context.Server_AttendanceData
//    //        .Where(x =>
//    //            (!fromDate.HasValue || x.DateOffice >= fromDate) &&
//    //            (!toDate.HasValue || x.DateOffice <= toDate))
//    //        .ToListAsync();

//    //    return View(data);
//    //}

//}



using HRMS2.Data;
using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HRMS2.Controllers
{
    public class AttendanceReportController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly VTSAttendanceIntegrationService _syncService;

        public AttendanceReportController(
            HRMSDbContext context,
            VTSAttendanceIntegrationService syncService)
        {
            _context = context;
            _syncService = syncService;
        }

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? sync)
        {
            /* -------------------------------
               MANUAL SYNC (Button Click)
               ------------------------------- */
            if (sync == 1)
            {
                // ✅ Default date handling
                DateTime startDate = fromDate ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                DateTime endDate = toDate ?? DateTime.Today;

                await _syncService.InsertLocalAttendanceFromServerAsync(startDate, endDate);

                TempData["msg"] = "Attendance synced successfully!";
                return RedirectToAction(nameof(Index));
            }

            /* -------------------------------
               LOAD ATTENDANCE REPORT
               ------------------------------- */
            var data = _context.Server_AttendanceData.AsQueryable();

            if (fromDate.HasValue)
            {
                DateTime from = fromDate.Value.Date;
                data = data.Where(x => x.DateOffice >= from);
            }

            if (toDate.HasValue)
            {
                DateTime to = toDate.Value.Date.AddDays(1).AddTicks(-1);
                data = data.Where(x => x.DateOffice <= to);
            }

            // Optional filter: Present / Absent only
            data = data.Where(x => x.PresentValue == 1 || x.AbsentValue == 1);

            var result = await data
                .OrderByDescending(x => x.DateOffice)
                .Take(1000)
                .ToListAsync();

            return View(result);
        }
    }
}
