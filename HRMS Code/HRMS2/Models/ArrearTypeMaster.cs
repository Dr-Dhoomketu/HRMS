using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ArrearTypeMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ArrearId { get; set; }

        [Required]
        [StringLength(20)]
        public string ArrearCode { get; set; }

        //[Required]
        //[StringLength(100)]
        [Required(ErrorMessage = "Arrear Name is required")]
        [StringLength(50, MinimumLength = 2,
        ErrorMessage = "Arrear Name must be between 2 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9\s\-']+$",
        ErrorMessage = "Only letters, numbers, spaces, hyphen (-) and apostrophe (') are allowed")]
        public string ArrearTypeName { get; set; }

        [StringLength(200)]
        public string? Description { get; set; }

        public bool IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        [Column(TypeName = "date")]
        public DateTime? FromDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime? ToDate { get; set; }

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
