using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Models
{
    public class Penalty
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }

        public DateTime PenaltyDate { get; set; }
        public string PenaltyType { get; set; }    // Amount / Attendance

        // Only for Amount type
        [Column(TypeName = "decimal(18,4)")]
        public decimal? PenaltyAmount { get; set; }

        // Only for Attendance type
        public string? AttendanceType { get; set; } // HalfDay / FullDay

        public string PenaltyReason { get; set; }

        public DateTime? CreatedOn { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public string? ModifiedBy { get; set; }

        [ValidateNever]
        public Employee Employee { get; set; }
    }
}
