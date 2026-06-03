
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class EmployeeShift
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        [Required]
        public DateTime ShiftDate { get; set; }

        [Required]
        public int ShiftId { get; set; }
        public ShiftMaster? Shift { get; set; }

        public int CompanyId { get; set; }
        public int LocationId { get; set; }

        public DateTime CreatedDate { get; set; }


    }
}

