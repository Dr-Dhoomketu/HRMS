using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class EmployeeQualifications
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        [Display(Name = "Qualification Name")]
        public string Name { get; set; }
        [Display(Name = "Institute / University Name")]
        public string Institute { get; set; }
        [Range(1900, 2100, ErrorMessage = "Please enter a valid year.")]
        [Display(Name = "From Year")]
        public int From { get; set; }
        [Range(1900, 2100, ErrorMessage = "Please enter a valid year.")]
        [Display(Name = "To Year")]
        public int To { get; set; }
        [Display(Name = "Percentage / CGPA")]
        [Precision(7,4)]
        [Range(0, 100.0000)]
        public decimal? Grade { get; set; }
        [Display(Name = "Certificate")]
        public string? CertificatePath { get; set; }
    }
}
