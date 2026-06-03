using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class LoanEMIRoster
    {
        [Key]
        public int id { get; set; }
        public int MonthNo { get; set; }
        public DateTime EMIStartDate { get; set; }
        public decimal Principal { get; set; }
        public decimal Interest { get; set; }
        public decimal EMI { get; set; }
        public decimal Balance { get; set; }

        public string Status { get; set; }   //  NEW
    }
}
