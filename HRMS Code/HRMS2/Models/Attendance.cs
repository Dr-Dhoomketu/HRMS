using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Attendance
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }

        [ForeignKey("EmployeeId")]
        public Employee? Employee { get; set; }
        [Required]
        public DateTime ADate { get; set; }      // Attendance Date

        [Required]
        public string? Status { get; set; }       // P / A / H / WO

        public bool? SandwichApplied { get; set; } = false;
        public bool? PenaltyApplied { get; set; } = false;
        public double? Penalty { get; set; } = 0.0;
        public TimeOnly? InTime { get; set; }

        public TimeOnly? OutTime { get; set; }

        public TimeOnly? TotalWorkingHours { get; set; }
        public TimeOnly? OvertimeHours { get; set; }
        public TimeOnly? ApprovedOvertimeHours { get; set; }

        public int CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }
        public int? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public string? Location { get; set; }

        public string? FaceID { get; set; }
    }
}
