namespace HRMS2.Models
{
    public class GracePeriod
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        public int Grace { get; set; } = 180;

        public int TempGrace { get; set; } = 0;
        public DateOnly? TempGraceFromDate { get; set; } = null;
        public DateOnly? TempGraceToDate { get; set; } = null;


        public int LateDuration { get; set; } = 0;
        public int ProcessedLateDuration { get; set; } = 0;
        public double AttendanceDeducted { get; set; } = 0;
        public double LeaveDeducted { get; set; } = 0;
        public bool IsActive { get; set; } = false;
    }
}