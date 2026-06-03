using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class EmployeeBankDetails
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        [Display(Name = "Bank Name")]
        public string BankName { get; set; }
        [Display(Name = "Account Number")]
        public string AccountNumber { get; set; }
        [Display(Name = "Branch Name")]
        public string? BranchName { get; set; }
        [Display(Name = "Bank Code Type")]
        public string BankCodeType { get; set; }
        [Display(Name = "Bank Code")]
        public string BankCode { get; set; }
        [Display(Name = "ESIC Number")]
        public string? ESICNumber { get; set; }
        [Display(Name = "UAN Number")]
        public string? UANNumber { get; set; }
        [Display(Name = "PF Number")]
        public string? PFNumber { get; set; }
    }
}
