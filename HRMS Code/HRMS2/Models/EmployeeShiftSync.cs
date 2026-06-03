namespace HRMS2.Models
{
    public class EmployeeShiftSync
    {
        public int Id { get; set; }
        public string EmpCode { get; set; }
        public DateTime ShiftDate { get; set; }
        public string ShiftName { get; set; }
        public int CompanyId { get; set; }
        public int LocationId { get; set; }
        public DateTime UpdatedOn { get; set; }
    }

}
