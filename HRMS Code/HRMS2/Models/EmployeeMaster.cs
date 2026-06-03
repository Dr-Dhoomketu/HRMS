using HRMS2.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class EmployeeMaster
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int id { get; set; }

    [Required(ErrorMessage = "Employee ID is required")] 
    public string? EmployeeID { get; set; }

    [Required(ErrorMessage = "First Name is required")]
    public string FirstName { get; set; }
    [Required(ErrorMessage = "Last Name is required")]
    public string? LastName { get; set; }
    public string? Gender { get; set; }
    [Required(ErrorMessage = "Please select gender")]
    public DateTime? DOB { get; set; }
    public DateTime? DOJ { get; set; }
    public string? MaritalStatus { get; set; }
    [Required(ErrorMessage = "Mobile Number is required")]
    [RegularExpression(@"^[0-9]{15}$", ErrorMessage = "Enter a valid 15-digit mobile number")]
    public string MobileNumber { get; set; }
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    public string? Email { get; set; }
    public string? AadhaarNumber { get; set; }
    public string? BloodGroup { get; set; }
    public decimal? Height { get; set; }
    public decimal? Weight { get; set; }
    public string? IdentificationMarks { get; set; }
    public string? PhysicallyChallenged { get; set; }
    public string? Religion { get; set; }
    public string? CurrentAddress { get; set; }
    public string? PermanentAddress { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }
    public string? Country { get; set; }
    public string? Department { get; set; }
    public string? Designation { get; set; }
    public string? Grade { get; set; }
    public string? EmploymentType { get; set; }
    public string? ReportingManager { get; set; }
    public string? WorkLocation { get; set; }
    public string? ProbationPeriod { get; set; }
    public DateTime? ConfirmationDate { get; set; }
    public string? DrivingLicense { get; set; }
    public string? UANNumber { get; set; }
    public string? ESINumber { get; set; }
    public string? PANNumber { get; set; }

    // audit fields
    public string? CreatedBy { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string? ModifyBy { get; set; }
    public DateTime? ModifyDate { get; set; }


    public ICollection<Qualification> Qualifications { get; set; }
    public ICollection<Relative> Relatives { get; set; }
    public ICollection<Experience> Experiences { get; set; }
    public ICollection<Bank> Banks { get; set; }
    public ICollection<Vaccination> Vaccinations { get; set; }
    public ICollection<KYC> KYCs { get; set; }
}
