namespace HRMS2.Models
{
    public class ShiftChangeDto
    {
        public string EmpCode { get; set; }
        public DateTime ShiftDate { get; set; }
        public int NewShiftId { get; set; }
        public int? OldShiftId { get; set; }
    }
}
