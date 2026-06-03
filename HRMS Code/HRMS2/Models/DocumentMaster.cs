using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class DocumentMaster
    {
        [Key]
        public int DocumentId { get; set; }

        [Required]
        [ValidateNever]
        public int CompanyId { get; set; }

        [Required]
        [ValidateNever]
        public int Ref_LocationId { get; set; }

        [StringLength(50)]
        public string DocumentCode { get; set; }

        [StringLength(100)]
        public string DocumentName { get; set; }

        [StringLength(50)]
        public string? DocumentType { get; set; }

        [StringLength(255)]
        [ValidateNever]
        public string FileName { get; set; }

        [StringLength(500)]
        [ValidateNever]
        public string FilePath { get; set; }

        public bool IsMandatory { get; set; }
        public bool IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }
        public int? ModifiedBy { get; set; }

        [Column(TypeName = "date")]
        public DateTime? FromDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime? ToDate { get; set; }

        [ForeignKey(nameof(CompanyId))]
        public virtual CompanyMaster Company { get; set; }

        [ForeignKey(nameof(Ref_LocationId))]
        public virtual LocationMaster Location { get; set; }
    }

}
