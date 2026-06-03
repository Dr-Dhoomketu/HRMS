using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class EmployeeExperiences
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        [Display(Name = "Company Name")]
        public string CompanyName { get; set; }
        public string Designation { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "From Date")]
        public DateOnly From { get; set; }
        [Display(Name = "To Date")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateOnly To { get; set; }
        [Display(Name = "Total Years")]
        [Precision(4, 2)]
        public decimal? TotalYears { get; set; }
        [Display(Name = "Certificate")]
        public string? CertificatePath { get; set; }
    }

}
