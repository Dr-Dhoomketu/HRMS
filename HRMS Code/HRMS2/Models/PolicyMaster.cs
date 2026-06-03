using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DocumentFormat.OpenXml.Presentation;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace HRMS2.Models
{
    public class PolicyMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PolicyId { get; set; }

        [Required(ErrorMessage = "Company is required")]

        [ForeignKey("Company")]
        public int Ref_CompanyId { get; set; }

        [Required(ErrorMessage = "Location is required")]
        [ForeignKey("Location")]
        public int Ref_LocationId { get; set; }

        [Required]
        [StringLength(50)]
        public string PolicyCode { get; set; }

        [Required(ErrorMessage = "Policy Name is required")]
        [StringLength(100)]
        public string PolicyName { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }
        [Required(ErrorMessage = "Policy Type is required")]
        [StringLength(100)]
        public string PolicyType { get; set; }

        [Required(ErrorMessage = "Effective From date is required")]
        [DataType(DataType.Date)]
        public DateTime EffectiveFrom { get; set; }

        [Required(ErrorMessage = "Effective To date is required")]
        [DataType(DataType.Date)]
        public DateTime? EffectiveTo { get; set; }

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
        public virtual CompanyMaster Company { get; set; }
        [ValidateNever]
        public virtual LocationMaster Location { get; set; }
        [NotMapped]   // VERY IMPORTANT → prevents EF from trying to store this in PolicyMaster table
        public List<PolicyCondition> Conditions { get; set; } = new List<PolicyCondition>();
        public ICollection<PolicyCondition>? PolicyConditions { get; set; }


    }
}
