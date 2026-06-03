using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class KYC
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int KYCID { get; set; }
        public string EmployeeID { get; set; } // FK → Employee.id
        [ForeignKey("EmployeeID")]
        public EmployeeMaster Employee { get; set; }
        // public int? EmployeeID { get; set; }
        public string? KYCDLPath { get; set; }
        public string? KYCPANPath { get; set; }
        public string? KYCAadhaarPath { get; set; }
        public string? KYCPassportPath { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifyBy { get; set; }
        public DateTime? ModifyDate { get; set; }

        // For file upload binding
        [NotMapped]
        public IFormFile? KYCDL { get; set; }

        [NotMapped]
        public IFormFile? KYCPAN{ get; set; }

        [NotMapped]
        public IFormFile? KYCAadhaar { get; set; }

        [NotMapped]
        public IFormFile? KYCPassport { get; set; }
    }


}
