using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS2.ViewModels
{
    public class AttendanceFilterVM
    {
        public string? SelectedEmpCode { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        public List<SelectListItem> EmployeeList { get; set; } = new();

        public List<AttendanceResultVM> Results { get; set; } = new();

        public string DayName { get; set; } = "";

        public int Present { get; set; }

        public int Absent { get; set; }

        public int WeekOff { get; set; }

        public int Holiday { get; set; }
    }

    public class AttendanceResultVM
    {
        public int Id { get; set; }

        public string EmpCode { get; set; }
        public string EmpName { get; set; }
        public DateTime DateOffice { get; set; }
        public TimeOnly? InTime { get; set; }
        public TimeOnly? OutTime { get; set; }
        public string ShiftName { get; set; } = "-";
        public TimeSpan? ShiftStartTime { get; set; }
        public TimeSpan? ShiftEndTime { get; set; }
        public string Status { get; set; }

        public TimeOnly? TotalWorkingHours { get; set; }
        public TimeOnly? OvertimeHours { get; set; }
    }

}
