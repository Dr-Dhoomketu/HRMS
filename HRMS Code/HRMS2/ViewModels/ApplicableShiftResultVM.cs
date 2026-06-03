using HRMS2.Models;

namespace HRMS2.ViewModels
{
    public class ApplicableShiftResultVM
    {
        public TimeSpan Duration { get; set; }
        public decimal Hours { get; set; }
        public bool FromIsAfterShiftStart { get; set; }
        public DateTime ShiftStart { get; set; }
        public ShiftMaster Shift { get; set; } = null!;
    }

}
