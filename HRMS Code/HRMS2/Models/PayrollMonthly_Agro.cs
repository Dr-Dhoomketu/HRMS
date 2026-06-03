using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class PayrollMonthly_Agro
    {
  
        [Key]
        public int PayrollId { get; set; }

        public int EmployeeId { get; set; }
        public string EmpName { get; set; }

        public int CompanyId { get; set; }
        public int LocationId { get; set; }
        public int CategoryId { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        public decimal PresentDays { get; set; }
        public decimal HalfDays { get; set; }
        public decimal AbsentDays { get; set; }
        public decimal LeaveDays { get; set; }
        public decimal HolidayDays { get; set; }
        public decimal WeekOffDays { get; set; }
        public decimal ODFullDays { get; set; }
        public decimal ODHalfDays { get; set; }
        public decimal SandwichAbsentDays { get; set; }

        public decimal TotalPayDays { get; set; }

        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }

        public bool IsLocked { get; set; }
        public DateTime CreatedDate { get; set; }

     
        public ICollection<PayrollMonthlyDetails_Agro> Details { get; set; }
        [ForeignKey(nameof(EmployeeId))]
        public Employee Employee { get; set; }
    }
}
