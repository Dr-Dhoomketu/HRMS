using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class GatePass
    {
        [Key]
        public int Id { get; set; }

        // Master References
        [Required]
        public int Ref_CompanyId { get; set; }
        [Required]

        public int Ref_LocationId { get; set; }
        [Required]
        public int Ref_DepartmentId { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        [Required]
        public string GatePassNo { get; set; }
        public DateTime? GatePassDate { get; set; }
        [Required]
        public string Purpose { get; set; }
        [Required]
        public string GatePassType { get; set; } // Office / Personal
        public DateTime RequestDateTime { get; set; }
        //[Required]
        //public TimeSpan OutTime { get; set; }
        //[Required]
        //public TimeSpan InTime { get; set; }

        //[Required(ErrorMessage = "From Date & Time is required")]
        [Display(Name = "From Time")]
        [DataType(DataType.DateTime)]
        public DateTime FromDate { get; set; }

        //[Required(ErrorMessage = "To Date & Time is required")]
        [Display(Name = "To Time")]
        [DataType(DataType.DateTime)]
        public DateTime ToDate { get; set; }

        public int TotalMinutes { get; set; }
        [ValidateNever]
        public string Status { get; set; } // Pending, HODApproved, HRApproved, Rejected

        public int? HODApprovedBy { get; set; }
        public DateTime? HODApprovedOn { get; set; }

        public int? HRApprovedBy { get; set; }
        public DateTime? HRApprovedOn { get; set; }

        public string? Remarks { get; set; }
        public DateTime? CreatedOn { get; set; }

        // Navigation Properties
        [ForeignKey("Ref_CompanyId")]
        [ValidateNever]
        public CompanyMaster Company { get; set; }

        [ForeignKey("Ref_LocationId")]
        [ValidateNever]
        public LocationMaster Location { get; set; }

        [ForeignKey("Ref_DepartmentId")]
        [ValidateNever]
        public DepartmentMaster Department { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public int? ModifiedBy { get; set; }
        [NotMapped]
        public bool CanApprove { get; set; }
        [ValidateNever]
        [Display(Name = "Approver")]
        public string? Approver { get; set; }
        [ValidateNever]
        [Display(Name = "Approval Date")]
        public DateTime? ApprovalDate { get; set; }
        [ValidateNever]
        public ICollection<GatePassApprovalHistory> ApprovalHistories { get; set; }
    }
}
