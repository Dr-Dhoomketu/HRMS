namespace HRMS2.Services
{
    public class AttendanceBackgroundService : BackgroundService
    {
        private readonly ILogger<AttendanceBackgroundService> _logger;
        private readonly IServiceProvider _serviceProvider;

        public AttendanceBackgroundService(
            ILogger<AttendanceBackgroundService> logger,
            IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Attendance Background Service started at {time}", DateTime.Now);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var attendanceService =
                        scope.ServiceProvider.GetRequiredService<VTSAttendanceIntegrationService>();

                    // 🔹 Sync CURRENT MONTH
                    DateTime fromDate = DateTime.Today.Date.AddDays(-1);
                    DateTime toDate = DateTime.Today.Date.AddDays(1);

                    await attendanceService.SyncAttendanceDataAsync(fromDate, toDate);

                    _logger.LogInformation("Attendance sync completed at {time}", DateTime.Now);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Attendance sync failed");
                }

                // 🔁 Run every 1 hour
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
}