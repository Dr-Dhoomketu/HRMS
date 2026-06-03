using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Models
{
    public class EmployeeVaccinations
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        [Display(Name = "Vaccination Name")]
        public string? VaccineName { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateOnly? Date { get; set; }
        [Display(Name = "Dose Number")]
        public int? DoseNumber { get; set; }
        [Display(Name = "Certificate")]
        public string? CertificatePath { get; set; }
    }
}
