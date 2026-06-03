using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class PayrollEmployeeDeduction
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }

        public int CompanyId { get; set; }
        public int LocationId { get; set; }

        public string HeadName { get; set; }
        [Precision(18, 2)]
        public decimal Amount { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public int? PenaltyId { get; set; }
    }
}
