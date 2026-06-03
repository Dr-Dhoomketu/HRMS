namespace HRMS2.ViewModels
{
    public class TodayAttendanceVM
    {
        public string EmpCode { get; set; }
        public string EmpName { get; set; }
        public string Department { get; set; }
        public string Status { get; set; }
        public string PunchIn { get; set; }
        public int LateMinutes { get; set; }
    }
}
