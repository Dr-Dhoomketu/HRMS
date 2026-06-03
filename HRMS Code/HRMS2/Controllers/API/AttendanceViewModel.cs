namespace NV_API.Controllers
{
    internal class AttendanceViewModel
    {
        public string AttendanceType { get; set; }
        public DateTime SelectedDate { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}