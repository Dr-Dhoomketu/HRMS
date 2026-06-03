using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Index(nameof(CompanyCode), nameof(FromDate), IsUnique = true)]
    public class CompanyMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CompanyId { get; set; }

        [ForeignKey("CorporateMaster")]
        public int Ref_CorporateId { get; set; }

        [Required]
        [StringLength(50)]
        public string? CompanyCode { get; set; }

        //[Required]
        //[StringLength(150)]
        [Required(ErrorMessage = "Company Name is required")]
        [StringLength(50, MinimumLength = 2,
        ErrorMessage = "Company Name must be between 2 and 50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9\s\-']+$",
        ErrorMessage = "Only letters, numbers, spaces, hyphen (-) and apostrophe (') are allowed")]
        public string? CompanyName { get; set; }

        [StringLength(255)]
        public string? LogoPath { get; set; }
        [Required]
        [StringLength(100)]
        public string? Email { get; set; }
        [Required]
        [StringLength(20)]
        public string? PhoneNumber { get; set; }
        [Required]
        [StringLength(100)]
        public string? Website { get; set; }
        [Required]
        [StringLength(200)]
        public string? AddressLine1 { get; set; }

        [StringLength(200)]
        public string? AddressLine2 { get; set; }

        public int? CityId { get; set; }
        public City? City { get; set; }

        public int? StateId { get; set; }
        public State? State { get; set; }

        public int? CountryId { get; set; }
        public Country? Country { get; set; }
        [Required]
        [StringLength(10)]
        public string? PostalCode { get; set; }
        [Required]
        [StringLength(100)]
        public string? IndustryType { get; set; }
        [Required]
        [StringLength(50)]
        public string? CompanyType { get; set; }
        [Required]
        [Column(TypeName = "date")]
        [DataType(DataType.Date)]
        public DateTime? FoundedDate { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }
        public int? ModifiedBy { get; set; }
        [Required]
        [Column(TypeName = "date")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [Column(TypeName = "date")]
        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        public ICollection<LeaveMaster>? LeaveMasters { get; set; }
    }
}
