using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class HolidayMaster
    {
        [Key]
        public int HolidayId { get; set; }

        [Required]
        [ForeignKey("Company")]
        public int Ref_CompanyId { get; set; }

        [Required]
        [ForeignKey("Location")]
        public int Ref_LocationId { get; set; }

        //[Required]
        //[StringLength(150)]
        [Required(ErrorMessage = "Holiday title is required")]
        [StringLength(50, MinimumLength = 2,
        ErrorMessage = "Holiday title must be between 2 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9\s\-']+$",
        ErrorMessage = "Only letters, numbers, spaces, hyphen (-) and apostrophe (') are allowed")]
        public string HolidayTitle { get; set; }

        [Column(TypeName = "date")]
        public DateTime HolidayFromDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime HolidayToDate { get; set; }

        [Required(ErrorMessage = "Calendar Year is required")]
        [StringLength(4, ErrorMessage = "Calendar Year must be 4 digits", MinimumLength = 4)]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Calendar Year must be a 4-digit number (e.g., 2025)")]
        public string CalenderYear { get; set; }

        [StringLength(255)]
        public string? Description { get; set; }

        [Display(Name = "Optional")]
        public bool IsOptional { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        [Column(TypeName = "date")]
        public DateTime? FromDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime? ToDate { get; set; }
        [ValidateNever]
        public CompanyMaster? Company { get; set; }
        [ValidateNever]
        public LocationMaster? Location { get; set; }

    }
}
