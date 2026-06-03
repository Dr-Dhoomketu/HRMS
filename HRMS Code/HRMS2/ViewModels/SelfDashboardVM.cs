namespace HRMS2.ViewModels
{
    public class SelfDashboardVM
    {
        public int SelectedMonth { get; set; }
        public int SelectedYear { get; set; }

        public string? SelectedEventFilter { get; set; }

        // Existing
        public List<CelebrationVM> Celebrations { get; set; } = new();
        public List<NotificationVM> Notifications { get; set; } = new();
        public List<LeaveSummaryVM> LeaveSummary { get; set; } = new();

        public DateTime? UpcomingHolidayDate { get; set; }
        public string? UpcomingHolidayName { get; set; }

        public int ActiveCompanyCount { get; set; }
        public int ActiveLocationCount { get; set; }
        public int ActiveEmployeeCount { get; set; }

        public decimal PendingLeaves { get; set; }
        public decimal ApprovedLeaves { get; set; }
        public decimal RejectedLeaves { get; set; }
        public decimal AbsentDays { get; set; }
        public decimal WorkedDays { get; set; }


        public int LateDays { get; set; }
        public int LateMinutes { get; set; }
        public int GraceLeft { get; set; }

        public List<AttendanceLeaveSummaryVM> Summary { get; set; } = new();

        // NEW SECTIONS
        public List<AnnouncementVM> Announcements { get; set; } = new();
        public List<EmployeeStatusVM> EmployeeStatuses { get; set; } = new();

        public AttendanceVM TodayAttendance { get; set; } = new();

        public LateComingVM LateComing { get; set; } = new();

        public QuickRequestVM QuickRequests { get; set; } = new();

        // Calendar: key = "YYYY-MM-DD", value = "Working" | "WFH" | "Leave" | "Late" | "Absent" | "Holiday" | "Weekend"
        public Dictionary<string, string> AttendanceCalendar { get; set; } = new();
    }

    public class LeaveSummaryVM
    {
        public int LeaveTypeId { get; set; }
        public string LeaveTypeName { get; set; }
        public decimal Count { get; set; }
    }

    public class CelebrationVM
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string? PhotoPath { get; set; }
        public string EventType { get; set; }
        public DateTime EventDate { get; set; }
        public int? YearsCompleted { get; set; }
    }

    public class NotificationVM
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string LeaveType { get; set; }
        public string Status { get; set; }
        public DateTime StartDate { get; set; }
        public string? Photo { get; set; }
    }

    public class AttendanceLeaveSummaryVM
    {
        public string Name { get; set; }
        public int Count { get; set; }
    }

    public class AnnouncementVM
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime PublishDate { get; set; }
    }

    public class EmployeeStatusVM
    {
        public string Name { get; set; }
        public string Status { get; set; }
        public string? Photo { get; set; }
    }

    public class AttendanceVM
    {
        public string PunchIn { get; set; }
        public string PunchOut { get; set; }
        public string TotalHours { get; set; }
    }

    public class LateComingVM
    {
        public int Days { get; set; }
        public int Minutes { get; set; }
        public int Requests { get; set; }

    }

    public class QuickRequestVM
    {
        public int CompOff { get; set; }
        public int Overtime { get; set; }
        public int OnDuty { get; set; }
        public int Expense { get; set; }
    }
}


//namespace HRMS2.ViewModels
//{
//    public class SelfDashboardVM
//    {
//        public int SelectedMonth { get; set; }
//        public int SelectedYear { get; set; }
//        public List<CelebrationVM> Celebrations { get; set; } = new();
//        public string? SelectedEventFilter { get; set; }


//        public List<NotificationVM> Notifications { get; set; } = new();
//        public List<LeaveSummaryVM> LeaveSummary { get; set; } = new();
//        public DateTime? UpcomingHolidayDate { get; set; }
//        public string? UpcomingHolidayName { get; set; }

//        public int ActiveCompanyCount { get; set; }
//        public int ActiveLocationCount { get; set; }
//        public int ActiveEmployeeCount { get; set; }

//        public decimal ApprovedLeaves { get; set; }
//        public decimal RejectedLeaves { get; set; }
//        public decimal AbsentDays { get; set; }
//        public decimal WorkedDays { get; set; }
//        public List<AttendanceLeaveSummaryVM> Summary { get; set; } = new();
//    }
//    public class LeaveSummaryVM
//    {
//        public int LeaveTypeId { get; set; }
//        public string LeaveTypeName { get; set; }
//        public decimal Count { get; set; }
//    }
//    public class CelebrationVM
//    {
//        public int EmployeeId { get; set; }
//        public string EmployeeName { get; set; }
//        public string? PhotoPath { get; set; }
//        public string EventType { get; set; }   // Birthday / Anniversary
//        public DateTime EventDate { get; set; }
//        public int? YearsCompleted { get; set; }
//    }


//    public class NotificationVM
//    {
//        public string EmployeeName { get; set; }
//        public string EmployeeCode { get; set; }
//        public string LeaveType { get; set; }
//        public string Status { get; set; }
//        public DateTime StartDate { get; set; }
//    }
//    public class AttendanceLeaveSummaryVM
//    {
//        public string Name { get; set; }

//        public int Count { get; set; }
//    }
//}
