using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class PayrollMonthlyDetails_Agro
    {
        [Key]
        public int PayrollDetailId { get; set; }

        
        public int PayrollId { get; set; }

        public string HeadName { get; set; }
        public string HeadType { get; set; } 
        public decimal Amount { get; set; }

        
        [ForeignKey("PayrollId")]
        public PayrollMonthly_Agro PayrollMonthly_Agro { get; set; }
    }

}
