namespace HRMS2.ViewModels
{
    public class AttendanceRegisterVM
    {
        public int Month { get; set; }
        public int Year { get; set; }

        public string? Department { get; set; }
        public string? SelectedEmpCode { get; set; }

        public List<EmployeeAttendanceVM> Register { get; set; } = new();
    }


    public class EmployeeAttendanceVM
    {
        public string EmpCode { get; set; } = "";
        public string EmpName { get; set; } = "";

        public Dictionary<int, AttendanceDayVM> Days { get; set; } = new();

        // 🔥 Dynamic status counts
        public Dictionary<string, decimal> StatusCounts { get; set; } = new();

        public decimal Total { get; set; }
        public string EmployeeName { get; set; }

        public int Percentage { get; set; }
    }


    public class AttendanceDayVM
    {
        public TimeOnly? InTime { get; set; }
        public TimeOnly? OutTime { get; set; }
        public string Status { get; set; } = "";
    }


}
