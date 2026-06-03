using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class LeaveBalanceDetail
    {
        public int Id { get; set; }
        public int? EmployeeId { get; set; }
        public Employee? Employee { get; set; }
        public string EmpName { get; set; }
        public int LeaveDetailId { get; set; }

        [Precision(18, 2)]
        public decimal LeaveCount { get; set; }

        [ForeignKey(nameof(LeaveDetailId))]
        public LookupDetail LeaveType { get; set; }

        public DateTime? LastCreditDate { get; set; }
    }
}
