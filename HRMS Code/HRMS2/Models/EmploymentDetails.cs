using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class EmploymentDetails
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        [ForeignKey("EmployeeId")]
        public Employee? Employee { get; set; }
        [Display(Name = "Company")]
        public int CompanyId { get; set; }
        public CompanyMaster? Company { get; set; }
        [Display(Name = "Location")]
        public int LocationId { get; set; }
        public LocationMaster? Location { get; set; }
        [Display(Name = "Department")]
        public int? DepartmentId { get; set; }
        public DepartmentMaster? Department { get; set; }
        [Display(Name = "Designation")]
        public int? DesignationId { get; set; }
        public DesignationMaster? Designation { get; set; }
        [Display(Name = "Employment Type")]
        public string EmploymentType { get; set; }
        [Display(Name = "Employee Category")]
        public int? EmployeeCategoryId { get; set; }
        [ForeignKey("EmployeeCategoryId")]
        public CategoryMaster? EmployeeCategory { get; set; }
        [Display(Name = "Salary Category")]
        public int? SalaryCategoryId { get; set; }
        [ForeignKey("SalaryCategoryId")]
        public CategoryMaster? SalaryCategory { get; set; }
        [Display(Name = "Grade")]
        public int? GradeId { get; set; }
        public GradeMaster? Grade { get; set; }
        [Display(Name = "Reporting Manager")]
        public int? ReportingManagerId { get; set; }
        [ForeignKey("ReportingManagerId")]
        public Employee? ReportingManager { get; set; }
        [Display(Name = "Head of Department")]
        public int? HODId { get; set; }
        [ForeignKey("HODId")]
        public Employee? HOD { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Date of Joining")]
        public DateOnly? DateOfJoining { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Confirmation Date")]
        public DateOnly? ConfirmationDate { get; set; }
        [Display(Name = "Probation Period (Months)")]
        public int? ProbationPeriod { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Resignation Date")]
        public DateOnly? ResignationDate { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Last Working Date")]
        public DateOnly? LastWorkingDate { get; set; }
        [Display(Name = "Overtime Eligibility")]
        public bool IsEligibleForOvertime { get; set; } = false;
    }
}
