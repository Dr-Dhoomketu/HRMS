
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class LeaveMaster
    {


        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LeaveId { get; set; }

        [Required]
        public int Ref_CompanyId { get; set; }

        [Required]
        public int Ref_LocationId { get; set; }

        [Required]
        public int Ref_CategoryId { get; set; }

        // ✅ Keep LeaveName as int? because it’s single-valued
        public int? LeaveName { get; set; }   // store LookupDetails.Id

        // ✅ Change LeaveType to string (supports "43,45")
        [StringLength(100)]
        public string? LeaveType { get; set; }

        [NotMapped]
        [ValidateNever]
        public List<string>? SelectedLeaveTypes { get; set; }


        // Display-only fields
        [NotMapped]
        [ValidateNever]
        public string? LeaveNameText { get; set; }

        [NotMapped]
        [ValidateNever]
        public string? LeaveTypeText { get; set; }



        [Required(ErrorMessage = "Leave Cycle is required")]
        [StringLength(50)]
        public string? LeaveCycle { get; set; }

       // [Range(0, double.MaxValue, ErrorMessage = "Leave Credit Count cannot be negative")]
        [Precision(18, 2)]
        public decimal LeaveCount { get; set; }

       // [Range(0, double.MaxValue, ErrorMessage = "Max Leaves cannot be negative")]
        [Precision(18, 2)]
        public decimal? MaxLeavesOneTime { get; set; }
        public bool HalfDayApplicable { get; set; }
        public bool ClubbingOfLeaves { get; set; }
        public bool CarryForward { get; set; }
        [Precision(18, 2)]
        public decimal? CarryForwardPercent { get; set; }
        [Precision(18, 2)]
        public decimal? LeaveAccumulationLimit { get; set; }
        public bool LeaveEncashment { get; set; }
        public bool EncashmentAllowed { get; set; }
        [StringLength(50)]
        public string? EncashmentBasedOn { get; set; }

        [Precision(18, 2)]
        public decimal? AdvanceLeavesProbation { get; set; }
        public bool AdvanceLeavesNotice { get; set; }
        [Precision(18, 2)]
        public decimal? LapseDays { get; set; }
        public bool NegativeBalanceAllow { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime ModifiedDate { get; set; } = DateTime.Now;
        public int CreatedBy { get; set; }
        public int ModifiedBy { get; set; }

        [Required(ErrorMessage = "From Date is required")]
        public DateTime FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        [ForeignKey(nameof(Ref_CompanyId))]
        public CompanyMaster? Company { get; set; }

        [ForeignKey(nameof(Ref_LocationId))]
        public LocationMaster? Location { get; set; }

        [ForeignKey(nameof(Ref_CategoryId))]
        public CategoryMaster? Category { get; set; }
        [Precision(18, 2)]
        public decimal? CycleInYears { get; set; }
    }
}
