using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class FinancialYearMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int FinId { get; set; }

        [Required]
        [StringLength(50)]
        public string FinancialYear { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime StartDate { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime EndDate { get; set; }

        public int Ref_LocationId { get; set; }

        public int CountryId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime? CreatedDate { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        [Column(TypeName = "date")]
        public DateTime? FromDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime? ToDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime? CalendarYearStart { get; set; }

        [Column(TypeName = "date")]
        public DateTime? CalendarYearEnd { get; set; }

        // Navigation properties
        public int Ref_CompanyId { get; set; }

        [ForeignKey(nameof(Ref_CompanyId))]
        [ValidateNever]
        public CompanyMaster Company { get; set; }

        [ForeignKey(nameof(Ref_LocationId))]
        [ValidateNever]
        public LocationMaster Location { get; set; }

        [ForeignKey(nameof(CountryId))]
        [ValidateNever]
        public Country Country { get; set; }

    }
}
