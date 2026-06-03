using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ContractorMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ContractorId { get; set; }

        //[Required]
        //[ForeignKey("LocationMaster")]
        //public int Ref_LocationId { get; set; }

        [Required]
        public string ContractorCompanyName { get; set; }
        [Required]
        public string AgreementNumber { get; set; }

        // File path to save in DB
        public string? ContractFilePath { get; set; }

        // File upload field (not saved in DB)
        [NotMapped]
        public IFormFile? ContractFile { get; set; }

        [Required]
        [StringLength(20)]
        public string ContractorCode { get; set; }

        [Required]
        [StringLength(100)]
        public string ContractorName { get; set; }

        [StringLength(100)]
        public string ContactPerson { get; set; }

        [StringLength(20)]
        public string ContactNumber { get; set; }

        [StringLength(100)]
        [EmailAddress]
        public string Email { get; set; }

        [StringLength(200)]
        public string Address { get; set; }

        [StringLength(30)]
        public string GSTNumber { get; set; }

        [StringLength(20)]
        public string PANNumber { get; set; }

        public bool IsActive { get; set; }

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

    }
}
