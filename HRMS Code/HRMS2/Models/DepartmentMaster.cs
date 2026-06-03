using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class DepartmentMaster
    {
        [Key]
        public int DepartmentId { get; set; }

        [Required, StringLength(50)]
        public string DepartmentCode { get; set; }

        //[Required, StringLength(100)]
        [Required(ErrorMessage = "Department Name is required")]
        [StringLength(50, MinimumLength = 2,
        ErrorMessage = "Department Name must be between 2 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9\s\-']+$",
        ErrorMessage = "Only letters, numbers, spaces, hyphen (-) and apostrophe (') are allowed")]
        public string DepartmentName { get; set; }

        [StringLength(255)]
        public string? Description { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }
        public int? ModifiedBy { get; set; }

        [Column(TypeName = "Date")]
        public DateTime? FromDate { get; set; }

        [Column(TypeName = "Date")]
        public DateTime? ToDate { get; set; }

        // Navigation properties

        public int Ref_CompanyId { get; set; }
        [ForeignKey("Ref_CompanyId")]
        [ValidateNever]
        public CompanyMaster? Company { get; set; }

        public int Ref_LocationId { get; set; }
        [ForeignKey("Ref_CompanyId")]
        [ValidateNever]
        public LocationMaster? Location { get; set; }
    }
}
