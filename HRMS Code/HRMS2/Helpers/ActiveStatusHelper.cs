public static class ActiveStatusHelper
{
    public static bool GetStatus(DateTime? from, DateTime? to)
    {
        var today = DateTime.Today;

        if (!from.HasValue) return false;
        if (!to.HasValue) return true;

        return to > today;
    }
}
