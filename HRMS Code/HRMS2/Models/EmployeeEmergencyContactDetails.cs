using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class EmployeeEmergencyContactDetails
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        [Display(Name = "Contact Name")]
        public string? ContactName { get; set; }
        public string? Relationship { get; set; }
        [Display(Name = "Contact Number")]
        [RegularExpression(@"^\d{10,15}$", ErrorMessage = "Enter a valid 10–15 digit phone number")]
        public long? ContactNumber { get; set; }
        public string? CountryCode { get; set; }
        [Display(Name = "Alternate Contact Number")]
        [RegularExpression(@"^\d{10,15}$", ErrorMessage = "Enter a valid 10–15 digit phone number")]
        public long? AlternateContactNumber { get; set; }
        [Display(Name = "Email Address")]
        [RegularExpression(@"^[\w\-\.]+@([\w-]+\.)+[\w-]{2,}$", ErrorMessage = "Enter a valid email address")]
        public string? EmailAddress { get; set; }
    }
}
