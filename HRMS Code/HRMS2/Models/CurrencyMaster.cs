using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class CurrencyMaster
    {
        [Key]
        public int CurrencyId { get; set; }

        [MaxLength(50)]
        public string? CurrencyCode { get; set; }

        [Required]
        [MaxLength(50)]
        public string? CurrencyName { get; set; }

        [MaxLength(10)]
        public string? Symbol { get; set; }

        [Required]
        public int CountryId { get; set; }

        [ForeignKey("CountryId")]
        [ValidateNever]
        public Country? Country { get; set; }

        [Required]
        public int Ref_LocationId { get; set; }

        [ForeignKey("Ref_LocationId")]
        [ValidateNever]
        public virtual LocationMaster? LocationMaster { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }
    }
}
