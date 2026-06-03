namespace HRMS2.Models
{
    public class ShiftCell
    {
        public DateTime Date { get; set; }

        // ✅ Submitted & saved
        public int? ShiftId { get; set; }

        // ✅ Display only (grid / excel)
        //public string? ShiftName { get; set; }
        public bool IsOff { get; set; }

        // ✅ ADD THIS
        public bool IsHoliday { get; set; }

    }
}
