using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Experience
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ExperienceID { get; set; }
        //public int? EmployeeID { get; set; }
        public string EmployeeID { get; set; } // FK → Employee.id
        [ForeignKey("EmployeeID")]
        public EmployeeMaster Employee { get; set; }
        public string? ExpCompanyName { get; set; }
        public string? ExpDesignation { get; set; }
        public string? ExpFrom { get; set; }
        public string? ExpTo { get; set; }
        public string? ExpCertificatePath { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifyBy { get; set; }
        public DateTime? ModifyDate { get; set; }

        [NotMapped] // 👈 This ensures EF won’t try to create a column
        public IFormFile? ExpCertificate { get; set; }
    }
}
