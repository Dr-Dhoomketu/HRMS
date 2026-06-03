using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class KRAHeader
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public int PeriodId { get; set; }
        public string Quarter { get; set; }

        public string DepartmentName { get; set; }
        public string DesignationName { get; set; }
        public string ReportingManagerName { get; set; }

        public string ApprovalStatus { get; set; } = "Pending";

        public string? Remarks { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public int? ModifyBy { get; set; }
        public DateTime ModifyDate { get; set; } = DateTime.Now;

    }
}
