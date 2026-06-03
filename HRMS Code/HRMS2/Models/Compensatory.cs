using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    [Table("Compensatory")]
    public class Compensatory
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        // Foreign keys
        [Display(Name = "Employee Id")]
        public int EmployeeId { get; set; }

        [Display(Name = "Approved By")]
        public int? ApproverId { get; set; }

        // Navigation properties
        [ForeignKey("EmployeeId")]
        [ValidateNever]
        public Employee? Employee { get; set; }


        [Display(Name = "Employee Code")]
        [StringLength(50)]
        public string? EmployeeCode { get; set; }

        [ForeignKey("ApproverId")]
        [ValidateNever]
        public Employee? ApprovedByEmployee { get; set; }

        // Required DateTime fields (with time)
        [Required(ErrorMessage = "From Date & Time is required")]
        [Display(Name = "From DateTime")]
        [DataType(DataType.DateTime)]
        public DateTime FromDate { get; set; }

        [Required(ErrorMessage = "To Date & Time is required")]
        [Display(Name = "To DateTime")]
        [DataType(DataType.DateTime)]
        public DateTime ToDate { get; set; }

        [Precision(18, 4)]
        [Display(Name = "Actual Hours")]
        public decimal? ActualHours { get; set; }

        [Display(Name = "Half Day")]
        public int? HalfDay { get; set; }

        [Display(Name = "Full Day")]
        public int? FullDay { get; set; }

        // Purpose
        [Display(Name = "Purpose")]
        [MaxLength(500)]
        public string? Purpose { get; set; }

        // Status + Audit
        [Display(Name = "Status")]
        public string Status { get; set; } = "Pending";

        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }

        [Display(Name = "Created On")]
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
        [NotMapped]
        public bool CanApprove { get; set; }
        public string? Remarks { get; set; }

        [Required]
        [Display(Name = "Leave Type")]
        public int LeaveTypeID { get; set; }
    }

}
