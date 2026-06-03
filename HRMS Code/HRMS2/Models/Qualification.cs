using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Qualification
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int QualificationID { get; set; }
        //public int? EmployeeID { get; set; }
        public string? EmployeeID { get; set; } // FK → Employee.id
        [ForeignKey("EmployeeID")]
        public EmployeeMaster Employee { get; set; }
        public string? DegreeName { get; set; }
        public string? University { get; set; }
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public string? GradePercentage { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifyBy { get; set; }
        public DateTime? ModifyDate { get; set; }
    }
}
