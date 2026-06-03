using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class MISAttendanceRegularization
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        public int? AttendanceId { get; set; }
        [ForeignKey("AttendanceId")]
        public Attendance? Attendance { get; set; }
        public DateOnly AttendanceDate { get; set; }

        public TimeOnly? InTime { get; set; }
        public TimeOnly? OutTime { get; set; }

        public string? Reason { get; set; }

        public int Status { get; set; } //0 -Pending, 1-Approved, 2-Rejected

        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedOn { get; set; }

        public int? ApprovalLevel { get; set; }
        public string? Remarks { get; set; }

        public string ApprovalStatus { get; set; } = "Pending";

        [NotMapped]
        public bool CanApprove { get; set; }
    }
}
