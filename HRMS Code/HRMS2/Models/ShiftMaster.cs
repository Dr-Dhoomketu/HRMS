using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ShiftMaster
    {
        [Key]
        public int ShiftId { get; set; }

        [Required]
        public int Ref_CompanyId { get; set; }

        [Required]
        public int Ref_LocationId { get; set; }

        [Required]
        [StringLength(50)]
        public string? ShiftCode { get; set; }

        [Required(ErrorMessage = "Shift Name is required")]
        [StringLength(50, MinimumLength = 1,
        ErrorMessage = "Shift Name must be between 1 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9\s\-']+$",
        ErrorMessage = "Only letters, numbers, spaces, hyphen (-) and apostrophe (') are allowed")]
        public string? ShiftName { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Display(Name = "NightShift")]
        public bool IsNightShift { get; set; }

        [StringLength(255)]
        public string? Description { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }


        [ForeignKey("Ref_CompanyId")]
        [ValidateNever]
        public virtual CompanyMaster? Company { get; set; }

        [ForeignKey("Ref_LocationId")]
        [ValidateNever]
        public LocationMaster? Location { get; set; }
    }
}
