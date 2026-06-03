using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.ViewModels
{
    public class AttendanceRuleVM
    {
        public List<AttendanceRuleRowVM> Rows { get; set; } = new List<AttendanceRuleRowVM>();
    }

    public class AttendanceRuleRowVM
    {
        public int Id { get; set; }

        [Display(Name = "Is In")]
        public bool IsIn { get; set; }

        [Display(Name = "Is Out")]
        public bool IsOut { get; set; }

        [Display(Name = "Is Holiday")]
        public bool IsHoliday { get; set; }

        [Display(Name = "Is Week Off")]
        public bool IsWeekOff { get; set; }

        [Display(Name = "Is Shift Off")]
        public bool IsShiftOff { get; set; }
        public bool IsAbsent { get; set; }
        public bool IsOD { get; set; }
        public bool IsLeave { get; set; }
        public bool IsGatePass { get; set; }


        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        public bool MarkDelete { get; set; }

        [Required(ErrorMessage = "Status is required")]
        [StringLength(50, ErrorMessage = "Status cannot exceed 50 characters")]
        [Display(Name = "Status")]
        public string Status { get; set; } = "";

        [Display(Name = "Max Hours")]
        [Range(0, 24, ErrorMessage = "Max hours must be between 0 and 24")]
        public decimal? MaxHours { get; set; }

        [Display(Name = "Min Hours")]
        [Range(0, 24, ErrorMessage = "Min hours must be between 0 and 24")]
        public decimal? MinHours { get; set; }
    }
}
