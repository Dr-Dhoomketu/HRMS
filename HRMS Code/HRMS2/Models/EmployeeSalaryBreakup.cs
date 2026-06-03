using System.ComponentModel.DataAnnotations.Schema;
using DocumentFormat.OpenXml.Presentation;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class EmployeeSalaryBreakup
    {
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        public int PayrollHeadId { get; set; }
        [ForeignKey("PayrollHeadId")]
        public PayrollHead PayrollHead { get; set; }
        public string Name { get; set; }
        public string PayrollHeadName { get; set; }
        [Precision(18, 2)]
        public decimal Amount { get; set; }
        public bool IsVisible { get; set; }
        public string HeadType { get; set; }
        public DateTime? HeadFromDate { get; set; }
        public DateTime? HeadToDate { get; set; }
        public DateTime BreakupFromDate { get; set; } = DateTime.Now;
        public DateTime? BreakupToDate { get; set; }
        public int CompanyId { get; set; }
        public int LocationId { get; set; }
        public int CategoryId { get; set; }

    }
}