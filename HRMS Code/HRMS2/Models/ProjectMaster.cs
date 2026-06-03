using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ProjectMaster
    {
        [Key]
        public int ProjectId { get; set; }

        [Required]
        [ForeignKey("Company")]
        public int? Ref_CompanyId { get; set; }

        [Required]
        [ForeignKey("Location")]
        public int? Ref_LocationId { get; set; }

        [Required]
        [StringLength(50)]
        public string? ProjectCode { get; set; }

        [Required]
        [StringLength(200)]
        public string? ProjectDescription { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        [StringLength(100)]
        public string? ProjectManager { get; set; }

        public bool IsActive { get; set; } = true;

        [StringLength(100)]
        public string? CreatedBy { get; set; }

        public DateTime? CreatedDate { get; set; } = DateTime.Now;

        [StringLength(100)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }

        // Navigation Properties (optional)
        public virtual CompanyMaster? Company { get; set; }
        public virtual LocationMaster? Location { get; set; }
    }
}
