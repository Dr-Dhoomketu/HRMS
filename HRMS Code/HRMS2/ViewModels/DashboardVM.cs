namespace HRMS2.ViewModels
{
    public class SelfDashboardVM
    {
        public int SelectedMonth { get; set; }
        public int SelectedYear { get; set; }
        public List<CelebrationVM> Celebrations { get; set; } = new();
        public string? SelectedEventFilter { get; set; }


        public List<NotificationVM> Notifications { get; set; } = new();
        public List<LeaveSummaryVM> LeaveSummary { get; set; } = new();
        public DateTime? UpcomingHolidayDate { get; set; }
        public string? UpcomingHolidayName { get; set; }

        public int ActiveCompanyCount { get; set; }
        public int ActiveLocationCount { get; set; }
        public int ActiveEmployeeCount { get; set; }

        public decimal ApprovedLeaves { get; set; }
        public decimal RejectedLeaves { get; set; }
        public decimal AbsentDays { get; set; }
        public decimal WorkedDays { get; set; }
        public List<AttendanceLeaveSummaryVM> Summary { get; set; } = new();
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
        public string EventType { get; set; }   // Birthday / Anniversary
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
    }
    public class AttendanceLeaveSummaryVM
    {
        public string Name { get; set; }

        public int Count { get; set; }
    }
}
