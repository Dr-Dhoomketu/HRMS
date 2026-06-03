using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    [Table("Server_AttendanceData")]
    public class ServerAttendanceData
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime DateOffice { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan? InTime { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan? OutTime { get; set; }

        [StringLength(50)]
        public string? DepartmentCode { get; set; }

        [StringLength(100)]
        public string? Designation { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan? ShiftStartTime { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan? ShiftEndTime { get; set; }

        [Precision(18, 2)]
        public decimal? LeaveValue { get; set; }

        [Precision(18, 2)]
        public decimal? PresentValue { get; set; }

        [Precision(18, 2)]
        public decimal? AbsentValue { get; set; }

        [Precision(18, 2)]
        public decimal? Holiday_Value { get; set; }

        [StringLength(50)]
        public string? Status { get; set; }

        [StringLength(50)]
        public string? Shift { get; set; }

        public DateTime? CreatedDate { get; set; }

        [StringLength(50)]
        public string? CreatedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }

        [StringLength(50)]
        public string? ModifyBy { get; set; }
    }
}
