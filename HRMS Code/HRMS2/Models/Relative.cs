using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Relative
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]

        public int RelativeID { get; set; }
        //public int? EmployeeID { get; set; }
        public string EmployeeID { get; set; } // FK → Employee.id
        [ForeignKey("EmployeeID")]
        public EmployeeMaster Employee { get; set; }
        public string? RelativeName { get; set; }
        public string? Relation { get; set; }
        public string? RelativeGender { get; set; }
        public int? RelativeAge { get; set; }
        public string? RelativeEmergencyContact { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifyBy { get; set; }
        public DateTime? ModifyDate { get; set; }
    }
}
