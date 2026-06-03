using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Table("Local_AttendanceData")]
    public class LocalAttendanceData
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

        public string? Status { get; set; }

        public DateTime SyncedDate { get; set; } = DateTime.Now;

        public int? ShiftId { get; set; }
        public int? Ref_CompanyId { get; set; }
        public int? Ref_LocationId { get; set; }
        public string? ShiftCode { get; set; }
        public string? ShiftName { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
    }
}
