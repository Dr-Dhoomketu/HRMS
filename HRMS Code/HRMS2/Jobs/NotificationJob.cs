using HRMS2.Data;
using HRMS2.Services;

public class NotificationJob
{
    private readonly NotificationEngine _engine;

    public NotificationJob(NotificationEngine engine)
    {
        _engine = engine;
    }

    public async Task Run()
    {
        await _engine.ProcessNotifications();
    }
}
