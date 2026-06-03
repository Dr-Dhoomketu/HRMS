using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class EmployeeRelatives
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        public string Name { get; set; }
        public string Relation { get; set; }
        public string Gender { get; set; }
        public int Age { get; set; }
        [Display(Name = "Contact Number")]
        [RegularExpression(@"^\d{10,15}$", ErrorMessage = "Enter a valid 10–15 digit phone number")]
        public int? ContactNumber { get; set; }
    }
}
