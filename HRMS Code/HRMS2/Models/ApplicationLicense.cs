using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ApplicationLicense
    {
        [Key]
        public int LicenseID { get; set; }

        //[ForeignKey("CorporateMasters")]
        //public string Corp_ID { get; set; }
        public string CorporateCode { get; set; }

        //[ForeignKey("CompanyMasters")]
        //public int Comp_ID { get; set; }

        [Required]
        [MaxLength(100)]
        public string LicenseCode { get; set; }

        public int NumberOfUsers { get; set; }

        [Column(TypeName = "date")]
        public DateTime AnnualRenewalDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime IssueDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime ExpiryDate { get; set; }

        public int NumberOfLicenseDays { get; set; }

        public bool IsActive { get; set; }

        public string? CreatedBy { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime CreatedDate { get; set; }

        public string? ModifiedBy { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime? ModifiedDate { get; set; }

        public int GracePeriodDays { get; set; }

        public DateTime GraceStartDate { get; set; }

        public int? No_Of_Company { get; set; }
    }
}
