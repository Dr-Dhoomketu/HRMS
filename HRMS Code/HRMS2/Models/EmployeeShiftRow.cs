namespace HRMS2.Models
{
    public class EmployeeShiftRow
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string Designation { get; set; }

        public List<ShiftCell> Shifts { get; set; } = new();
    }
}
