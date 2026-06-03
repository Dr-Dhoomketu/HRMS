using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class PayrollMonthly
    {
        [Key]
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public string? EmployeeCode { get; set; }

        public int CompanyId { get; set; }
        public int LocationId { get; set; }
        public int? EmployeeCategory { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        [Precision(10, 2)]
        public decimal PresentDays { get; set; }

        [Precision(10, 2)]
        public decimal AbsentDays { get; set; }

        [Precision(10, 2)]
        public decimal Holidays { get; set; }

        [Precision(10, 2)]
        public decimal WeekOffs { get; set; }

        [Precision(10, 2)]
        public decimal LeaveDays { get; set; }

        [Precision(10, 2)]
        public decimal ODDays { get; set; }


        public int PenaltyDaysCount { get; set; }
        [Precision(10, 2)]
        public decimal LateComingPenalty { get; set; }

        [Precision(10, 2)]
        public decimal TotalPenalty { get; set; }

        public bool SandwichApplied { get; set; }

        [Precision(10, 2)]
        public decimal TotalPayDays { get; set; }


        [Precision(18, 2)]
        public decimal TotalEarnings { get; set; }

        [Precision(18, 2)]
        public decimal TotalDeductions { get; set; }

        [Precision(18, 2)]
        public decimal NetPay { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public ICollection<PayrollSalaryDetail>? SalaryDetails { get; set; } = new List<PayrollSalaryDetail>();
    }
}
