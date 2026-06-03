using HRMS2.Services;

namespace HRMS2.Jobs
{
    public class EmployeeShiftJob
    {
        private readonly IEmployeeShiftService _service;

        public EmployeeShiftJob(IEmployeeShiftService service)
        {
            _service = service;
        }

        public async Task RunMonthlySync()
        {
            var today = DateTime.Today;
            await _service.SyncEmployeeShiftAsync(today.Month, today.Year);
        }
    }
}
