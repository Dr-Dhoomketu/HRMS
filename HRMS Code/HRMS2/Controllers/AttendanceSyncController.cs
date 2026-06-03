//using HRMS2.Services;
//using Microsoft.AspNetCore.Mvc;

//namespace HRMS2.Controllers
//{
//    public class AttendanceSyncController : Controller
//    {
//        private readonly AttendanceIntegrationService _attendanceService;

//        public AttendanceSyncController(
//            AttendanceIntegrationService attendanceService)
//        {
//            _attendanceService = attendanceService;
//        }

//        [HttpGet]
//        public async Task<IActionResult> Sync(
//            DateTime? startDate,
//            DateTime? endDate)
//        {
//            try
//            {
//                DateTime fromDate = startDate ?? DateTime.Today.AddDays(-2);
//                DateTime toDate = endDate ?? DateTime.Today;

//                await _attendanceService
//                    .SyncAttendanceDataAsync(fromDate, toDate);

//                return Ok($"Attendance sync completed from {fromDate:dd-MM-yyyy} to {toDate:dd-MM-yyyy}");
//            }
//            catch (Exception ex)
//            {
//                return Ok(ex.InnerException?.Message ?? ex.Message);
//            }
//        }


//    }
//}

using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;

namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AttendanceSyncController : Controller
    {
        private readonly VTSAttendanceIntegrationService _attendanceService;
        private readonly LeaveCreditService _leaveCreditService;

        public AttendanceSyncController(
            VTSAttendanceIntegrationService attendanceService,
            LeaveCreditService leaveCreditService)
        {
            _attendanceService = attendanceService;
            _leaveCreditService = leaveCreditService;
        }

        // Attendance Sync API
        [HttpGet("sync")]
        public async Task<IActionResult> Sync(
            DateTime? startDate,
            DateTime? endDate)
        {
            try
            {
                DateTime fromDate = startDate ?? DateTime.Today.AddDays(-2);
                DateTime toDate = endDate ?? DateTime.Today;

                await _attendanceService
                    .SyncAttendanceDataAsync(fromDate, toDate);

                return Ok(new
                {
                    success = true,
                    message = $"Attendance sync completed from {fromDate:dd-MM-yyyy} to {toDate:dd-MM-yyyy}"
                });
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    success = false,
                    message = ex.InnerException?.Message ?? ex.Message
                });
            }
        }

        // Leave Credit API
        [HttpGet("leave-credit")]
        public async Task<IActionResult> LeaveCredit(
            DateTime? startDate,
            DateTime? endDate)
        {
            try
            {
                DateTime fromDate = startDate ?? DateTime.Today;
                DateTime toDate = endDate ?? DateTime.Today;

                await _leaveCreditService.AutoCreditLeaves();

                return Ok(new
                {
                    success = true,
                    message = $"Leave credit executed successfully from {fromDate:dd-MM-yyyy} to {toDate:dd-MM-yyyy}"
                });
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    success = false,
                    message = ex.InnerException?.Message ?? ex.Message
                });
            }
        }
    }
}