using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    [Table("OnDuty")]
    public class OnDuty
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        // Foreign keys
        public int EmployeeId { get; set; }

        [Display(Name = "Approved By")]
        public int? ApproverId { get; set; }

        // Navigation properties
        [ForeignKey(nameof(EmployeeId))]
        [ValidateNever]
        public Employee? Employee { get; set; }

        [ForeignKey(nameof(ApproverId))]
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


        //[Column(TypeName = "decimal(18,4)")]
        [Display(Name = "Actual Hours")]
        [Precision(18, 4)]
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
    }

}