using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;

namespace HRMS2.Controllers
{
    public class EmployeeShiftController : Controller
    {
        private readonly IEmployeeShiftService _service;

        public EmployeeShiftController(IEmployeeShiftService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> Sync(int month, int year)
        {
            await _service.SyncEmployeeShiftAsync(month, year);
            return Ok($"Employee shift sync completed for {month}/{year}");
        }
    }
}
