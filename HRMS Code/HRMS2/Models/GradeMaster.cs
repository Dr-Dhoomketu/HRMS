using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class GradeMaster
    {
        [Key]
        public int GradeId { get; set; }

        [Required(ErrorMessage = "Please select a company.")]

        [ValidateNever]
        public int Ref_CompanyId { get; set; }

        [Required]
        [ForeignKey("DesignationMaster")]
        public int Ref_DesignationId { get; set; }

        [Required(ErrorMessage = "Please select a location.")]
        [ForeignKey("BranchMaster")]
        public int Ref_LocationId { get; set; }

        [Required]
        [StringLength(50)]
        public string GradeCode { get; set; }

        [Required(ErrorMessage = "Please select a Grade Name.")]
        [StringLength(100)]
        public string GradeName { get; set; }

        [Required(ErrorMessage = "Please select a Grade Level.")]

        public int GradeLevel { get; set; }

        [StringLength(255)]
        public string? Description { get; set; }

        public bool IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        [Required(ErrorMessage = "Please select a From Date.")]

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        [ForeignKey("Ref_CompanyId")]
        public CompanyMaster Company { get; set; }

        [ForeignKey("Ref_LocationId")]
        public LocationMaster Location { get; set; }

        [ForeignKey("Ref_DesignationId")]
        public DesignationMaster Designation { get; set; }

    }
}
