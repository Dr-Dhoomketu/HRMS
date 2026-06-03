using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class AttendanceRule
    {
        [Key]
        public int Id { get; set; }

        public bool IsIn { get; set; }
        public bool IsOut { get; set; }
        public bool IsHoliday { get; set; }
        public bool IsWeekOff { get; set; }
        public bool IsShiftOff { get; set; }
        public bool IsAbsent { get; set; }
        public bool IsOD { get; set; }
        public bool IsLeave { get; set; }
        public bool IsGatePass { get; set; }

        public bool IsActive { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "";

        public decimal? MaxHours { get; set; }
        public decimal? MinHours { get; set; }


        public DateTime CreatedDate { get; set; }
        public string CreatedBy { get; set; } = "";
        public DateTime? ModifiedDate { get; set; }
        public string ModifiedBy { get; set; } = "";
        public bool IsDeleted { get; set; }
    }
}