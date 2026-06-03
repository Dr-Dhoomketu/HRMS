using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class CategoryMaster
    {
        [Key]
        public int CategoryId { get; set; }
        [Required(ErrorMessage = "Category Type is required")]
        public string? CategoryType { get; set; }
        public string? CategoryCode { get; set; }

        [Required(ErrorMessage = "Category Name is required")]
        [StringLength(50, MinimumLength = 2,
        ErrorMessage = "Category Name must be between 2 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9\s\-']+$",
        ErrorMessage = "Only letters, numbers, spaces, hyphen (-) and apostrophe (') are allowed")]
        public string? CategoryName { get; set; }

        [Required(ErrorMessage = "Description is required")]
        public string? Description { get; set; }
        [Display(Name = "Active")]
        public bool IsActive { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public int? CreatedBy { get; set; }
        public int? ModifiedBy { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public ICollection<LeaveMaster>? LeaveMasters { get; set; }
        [ValidateNever]
        public ICollection<PayrollHeadCategoryBind> PayrollHeadBinds { get; set; }
        public int CategoryTypeValue { get; set; }

        // Navigation properties
        public int? Ref_CompanyId { get; set; }
        [ForeignKey("Ref_CompanyId")]
        [ValidateNever]
        public CompanyMaster? Company { get; set; }
        public int? Ref_LocationId { get; set; }
        [ForeignKey("Ref_LocationId")]
        [ValidateNever]
        public LocationMaster? Location { get; set; }
    }
}
