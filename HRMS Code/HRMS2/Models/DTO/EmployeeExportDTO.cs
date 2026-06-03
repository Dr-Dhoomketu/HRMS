using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models.DTO
{
    public class EmployeeExportDTO
    {
        //Employee Details
        public string? EmployeeCode { get; set; }
        [Display(Name = "Full Name")]
        public string? FullName { get; set; }
        [Display(Name = "Date Of Birth")]
        public DateOnly DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? BloodGroup { get; set; }
        [Display(Name = "Martial Status")]
        public string? MaritalStatus { get; set; }
        [Display(Name = "Anniversary Date")]
        public DateOnly? AnniversaryDate { get; set; }
        public string? Religion { get; set; }
        public string? Nationality { get; set; }
        public decimal? Height { get; set; }
        public decimal? Weight { get; set; }
        [Display(Name = "Government Id")]
        public string? GovernmentIdType { get; set; }
        [Display(Name = "Government Id Number")]
        public string? GovernmentIdNumber { get; set; }
        [Display(Name = "Current Address Line")]
        public string? CurrentAddress_AddressLine { get; set; }
        [Display(Name = "Current Country")]
        public string? CurrentAddress_Country { get; set; }
        [Display(Name = "Current State")]
        public string? CurrentAddress_State { get; set; }
        [Display(Name = "Current City")]
        public string? CurrentAddress_City { get; set; }
        [Display(Name = "Current PinCode")]
        public string? CurrentAddress_PinCode { get; set; }
        [Display(Name = "Permanent Address Line")]
        public string? PermanentAddress_AddressLine { get; set; }
        [Display(Name = "Permanent Country")]
        public string? PermanentAddress_Country { get; set; }
        [Display(Name = "Permanent State")]
        public string? PermanentAddress_State { get; set; }
        [Display(Name = "Permanent City")]
        public string? PermanentAddress_City { get; set; }
        [Display(Name = "Permanent PinCode")]
        public string? PermanentAddress_PinCode { get; set; }
        [Display(Name = "Country PhoneCode")]
        public string? CountryCode { get; set; }
        [Display(Name = "Contact Number")]
        public long? ContactNumber { get; set; }
        [Display(Name = "Alternate Contact Number")]
        public long? AlternateContactNumber { get; set; }
        [Display(Name = "Personal Email")]
        public string? PersonalEmail { get; set; }
        [Display(Name = "Work Email")]
        public string? WorkEmail { get; set; }
        public string? Status { get; set; }

        //EmploymentDetails
        [Display(Name = "Company")]
        public string? CompanyName { get; set; }
        [Display(Name = "Location")]
        public string? LocationName { get; set; }
        [Display(Name = "Department")]
        public string? DepartmentName { get; set; }
        [Display(Name = "Designation")]
        public string? DesignationName { get; set; }
        [Display(Name = "Employment Type")]
        public string? EmploymentType { get; set; }
        [Display(Name = "Employee Category")]
        public string? EmployeeCategory { get; set; }
        [Display(Name = "Salary Category")]
        public string? SalaryCategory { get; set; }
        [Display(Name = "Grade")]
        public string? Grade { get; set; }
        [Display(Name = "Reporting Manager EmployeeCode")]
        public string? ReportingManagerCode { get; set; }
        [Display(Name = "HOD EmployeeCode")]
        public string? HODCode { get; set; }
        [Display(Name = "Date of Joining")]
        public DateOnly? DateOfJoining { get; set; }
        [Display(Name = "Confirmation Date")]
        public DateOnly? ConfirmationDate { get; set; }
        [Display(Name = "Probation Period")]
        public int? ProbationPeriod { get; set; }
        [Display(Name = "Resignation Date")]
        public DateOnly? ResignationDate { get; set; }
        [Display(Name = "Last Working Date")]
        public DateOnly? LastWorkingDate { get; set; }


        // EmergencyContacts
        [Display(Name = "Emergency Contact Name")]
        public string? Emergency_ContactName { get; set; }
        [Display(Name = "Emergency Relationship")]
        public string? Emergency_Relationship { get; set; }
        [Display(Name = "Emergency Country PhoneCode")]
        public string? Emergency_CountryCode { get; set; }
        [Display(Name = "Emergency Contact Number")]
        public long? Emergency_ContactNumber { get; set; }
        [Display(Name = "Emergency Alternate Contact Number")]
        public long? Emergency_AlternateContactNumber { get; set; }
        [Display(Name = "Emergency Email")]
        public string? Emergency_EmailAddress { get; set; }

        // BankDetails       
        public string? BankName { get; set; }
        public string? AccountNumber { get; set; }
        public string? BranchName { get; set; }
        public string? BankCodeType { get; set; }
        public string? BankCode { get; set; }
        public string? ESICNumber { get; set; }
        public string? UANNumber { get; set; }
        public string? PFNumber { get; set; }
    }
    public class QualificationExportDTO
    {
        public string? EmployeeCode { get; set; }
        public string? EmployeeName { get; set; }
        public string? EmployeeStatus { get; set; }
        [Display(Name = "Qualification Name")]
        public string? Name { get; set; }
        [Display(Name = "Institute / University Name")]
        public string? Institute { get; set; }
        [Display(Name = "From Year")]
        public int From { get; set; }
        [Display(Name = "To Year")]
        public int To { get; set; }
        [Display(Name = "Percentage / CGPA")]
        public decimal? Grade { get; set; }
    }
    public class ExperienceExportDTO
    {
        public string? EmployeeCode { get; set; }
        public string? EmployeeName { get; set; }
        public string? EmployeeStatus { get; set; }
        [Display(Name = "Company Name")]
        public string? CompanyName { get; set; }
        public string? Designation { get; set; }
        [Display(Name = "From Date")]
        public DateOnly From { get; set; }
        [Display(Name = "To Date")]
        public DateOnly To { get; set; }
        [Display(Name = "Total Years")]
        public decimal? TotalYears { get; set; }
    }
}
