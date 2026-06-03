using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class Employee
    {
        [Key]
        public int Id { get; set; }
        [Display(Name = "Employee Code")]
        public string? EmployeeCode { get; set; }
        [Display(Name = "First Name")]
        public string FirstName { get; set; }
        [Display(Name = "Middle Name")]
        public string? MiddleName { get; set; }
        [Display(Name = "Last Name")]
        public string? LastName { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Date of Birth")]
        public DateOnly DateOfBirth { get; set; }
        public string Gender { get; set; }
        [Display(Name = "Blood Group")]
        public string? BloodGroup { get; set; }
        [Display(Name = "Marital Status")]
        public string? MaritalStatus { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Anniversary Date")]
        public DateOnly? AnniversaryDate { get; set; }
        public string? Religion { get; set; }
        public string Nationality { get; set; }
        [Precision(5, 2)]
        public decimal? Height { get; set; }
        [Precision(5, 2)]
        public decimal? Weight { get; set; }
        [Display(Name = "Government ID")]
        public string GovernmentIdType { get; set; }
        [Display(Name = "Government ID Number")]
        public string GovernmentIdNumber { get; set; }
        [Display(Name = "Government ID Document")]
        public string? GovernmentIdDocumentPath { get; set; }
        public Address? CurrentAddress { get; set; }
        public Address? PermanentAddress { get; set; }
        [Display(Name = "Contact Number")]
        [RegularExpression(@"^\d{10,15}$", ErrorMessage = "Enter a valid 10–15 digit phone number")]
        public long ContactNumber { get; set; }
        public string CountryCode { get; set; }
        [Display(Name = "Alternate Contact Number")]
        [RegularExpression(@"^\d{10,15}$", ErrorMessage = "Enter a valid 10–15 digit phone number")]
        public long? AlternateContactNumber { get; set; }
        [Display(Name = "Personal Email")]
        [RegularExpression(@"^[\w\-\.]+@([\w-]+\.)+[\w-]{2,}$", ErrorMessage = "Enter a valid email address")]
        public string? PersonalEmail { get; set; }
        [Display(Name = "Work Email")]
        [RegularExpression(@"^[\w\-\.]+@([\w-]+\.)+[\w-]{2,}$", ErrorMessage = "Enter a valid email address")]
        public string? WorkEmail { get; set; }
        public EmployeeEmergencyContactDetails? EmergencyContacts { get; set; }
        public EmploymentDetails? EmploymentDetails { get; set; }
        public ICollection<EmployeeQualifications>? Qualifications { get; set; } = new List<EmployeeQualifications>();
        public ICollection<EmployeeExperiences>? Experiences { get; set; } = new List<EmployeeExperiences>();
        public EmployeeBankDetails? BankDetails { get; set; }
        [Display(Name = "Employee Photo")]
        public string? EmployeePhotoPath { get; set; }
        public ICollection<EmployeeRelatives>? Relatives { get; set; } = new List<EmployeeRelatives>();
        public ICollection<EmployeeDocuments>? Documents { get; set; } = new List<EmployeeDocuments>();
        public ICollection<EmployeeVaccinations>? Vaccinations { get; set; } = new List<EmployeeVaccinations>();
        public string? OldEmployeeCode { get; set; }
        public string Status { get; set; } = "Active"; // Active, Inactive, Terminated, Retired, Rejoined, Transferred
        public int? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public string GetFullName()
        {
            return $"{FirstName} {(string.IsNullOrEmpty(MiddleName) ? "" : MiddleName + " ")}{(string.IsNullOrEmpty(LastName) ? "" : LastName)}".Trim();
        }
    }

    public class Address
    {
        [Display(Name = "Address Line")]
        public string? AddressLine { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? Country { get; set; }
        public string? PinCode { get; set; }
    }
}
