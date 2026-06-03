using System.ComponentModel.DataAnnotations;

namespace HRMS2.ViewModels
{
    public class LeaveApplyViewModel

    {
        public int Id { get; set; }
        public string EmployeeID { get; set; }
        public string EmployeeName { get; set; }
        public int DepartmentID { get; set; }
        public int LeaveTypeID { get; set; }
        public double Duration { get; set; }
        public string DayType { get; set; }
        [Required]
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }
        public string ApprovalStatus { get; set; }
        public bool CanApprove { get; set; }
    }

}
