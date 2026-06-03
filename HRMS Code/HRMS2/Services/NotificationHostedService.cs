namespace HRMS2.Services
{
    
        public class NotificationHostedService : BackgroundService
        {
            private readonly IServiceProvider _serviceProvider;

            public NotificationHostedService(IServiceProvider serviceProvider)
            {
                _serviceProvider = serviceProvider;
            }


        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                Console.WriteLine("Notification Job Running..."); // 👈 ADD THIS

                using var scope = _serviceProvider.CreateScope();

                var job = scope.ServiceProvider.GetRequiredService<NotificationJob>();
                await job.Run();

                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
    }
    
}
