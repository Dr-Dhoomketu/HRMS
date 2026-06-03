using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Table("Temp_AttendanceCalculation")]
    public class TempAttendanceCalculation
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public string EmpName { get; set; }

        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }
        public int EmployeeCategory { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        public decimal PresentDays { get; set; }
        public decimal AbsentDays { get; set; }
        public decimal MissingDays { get; set; }
        public decimal HolidayDays { get; set; }
        public decimal WeekOffDays { get; set; }
        public decimal HalfDays { get; set; }
        public decimal LeaveDays { get; set; }

        public int ODFullDays { get; set; }
        public decimal ODHalfDays { get; set; }
        public decimal TotalPayDays { get; set; }
        public int? SandwichAbsentDays { get; set; }     // 🔥 NEW
        public string? SandwichRemark { get; set; }
        public DateTime CreatedOn { get; set; } = DateTime.Now;
    }

}
