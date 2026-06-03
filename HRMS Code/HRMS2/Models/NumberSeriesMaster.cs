using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Models
{
    public class NumberSeriesMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int NumberSeriesMasterId { get; set; }

        [Required]
        [ForeignKey("Company")]
        public int Ref_CompanyId { get; set; }

        public int Ref_LocationId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }
        public int? ModifiedBy { get; set; }

        [ValidateNever]
        public virtual CompanyMaster Company { get; set; }
        [NotMapped]
        public List<NumberSeries> NumberSeriesPatterns { get; set; } = new List<NumberSeries>();
    }

}
