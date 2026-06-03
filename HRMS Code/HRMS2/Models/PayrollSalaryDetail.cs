using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class PayrollSalaryDetail
    {
        [Key]
        public int Id { get; set; }

        public int PayrollMonthlyId { get; set; }
        public PayrollMonthly PayrollMonthly { get; set; }
        public int EmployeeId { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }
        public string? HeadName { get; set; }     // Basic, HRA, PF etc
        public string? HeadType { get; set; }     // Earning / Deduction
        [Precision(18, 2)]
        public decimal Amount { get; set; }
    }
}

