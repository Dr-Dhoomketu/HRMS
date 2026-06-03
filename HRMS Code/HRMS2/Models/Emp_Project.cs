using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Emp_Project
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employees { get; set; }
        public string? WorkingProject { get; set; }
        public string? Sponsership { get; set; }
        public string? CostCentre { get; set; }
        public string? ParentLocation { get; set; }
        public string? ParentProject { get; set; }
        public string? ParentCountry { get; set; }
        public string? Company { get; set; }
        public string? ReportingManager { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifyBy { get; set; }
        public DateTime? ModifyDate { get; set; }
    }
}
