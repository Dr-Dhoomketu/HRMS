using HRMS2.Services;

namespace HRMS2.BackgroundServices
{
    public class AttendanceSyncBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AttendanceSyncBackgroundService> _logger;

        public AttendanceSyncBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<AttendanceSyncBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation(
                        $"Attendance Sync Started : {DateTime.Now}");

                    using (var scope =
                        _scopeFactory.CreateScope())
                    {
                        var attendanceService = scope
                            .ServiceProvider
                            .GetRequiredService<VTSAttendanceIntegrationService>();

                        DateTime startDate =
                            DateTime.Today.AddDays(-2);

                        DateTime endDate =
                            DateTime.Today;

                        await attendanceService
                            .SyncAttendanceDataAsync(
                                startDate,
                                endDate);
                    }

                    _logger.LogInformation(
                        $"Attendance Sync Completed : {DateTime.Now}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Attendance Sync Failed");
                }

                // Run every 1 hour
                try
                {
                    await Task.Delay(
                        TimeSpan.FromHours(1),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // Host is shutting down — exit cleanly
                    break;
                }
            }
        }
    }
}