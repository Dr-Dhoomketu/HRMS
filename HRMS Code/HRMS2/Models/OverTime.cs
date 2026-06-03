using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    [Table("OverTime")]
    public class OverTime
    {
        [Key]
        public int Id { get; set; }

        // Foreign keys
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        [Display(Name = "Approver")]
        public int? ApproverId { get; set; }    
        public int? ApproverLevel { get; set; }

        [ForeignKey(nameof(ApproverId))]
        public Employee? Approver { get; set; }

        [Required]
        [Display(Name = "Over Time Date")]
        public DateOnly OverTimeDate { get; set; }


        [Display(Name = "Over Time Hours")]
        public TimeOnly? OverTimeHours { get; set; }

        [Display(Name = "Purpose")]
        public string? Purpose { get; set; }

        // Status + Audit
        [Display(Name = "Status")]
        public string Status { get; set; } = "Pending";


        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }

        [Display(Name = "Created On")]
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
        public int? CreatedBy { get; set; }

        [NotMapped]
        public bool CanApprove { get; set; }
        [NotMapped]
        public TimeOnly? ActualOverTimeHours { get; set; }
        public string? Remarks { get; set; }

        public int? DepartmentId { get; set; }
        public DepartmentMaster? Department { get; set; }
        public int? ShiftId { get; set; }
        public ShiftMaster? Shift { get; set; }
    }

}