using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Models
{
    public class EmployeeDocuments
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        [Display(Name = "Document Name")]
        public string? DocumentName { get; set; }
        [Display(Name = "Document Value")]
        public string? DocumentValue { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Expiry Date")]
        public DateOnly? ExpiryDate { get; set; }
        [Display(Name = "Document")]
        [ValidateNever]
        public string? DocumentPath { get; set; }

    }
}
