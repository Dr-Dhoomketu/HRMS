using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class EmployeeLoanApplication
    {
        [Key]

        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        public int LoanTypeId { get; set; }


        [Required]
        public decimal RequestedAmount { get; set; }
        public decimal EMIAmount { get; set; }

        public int? RequestedTenureMonths { get; set; }

        public decimal? InterestRate { get; set; }

        public DateTime ApplyDate { get; set; } = DateTime.Now;

        public string Status { get; set; } = "Pending";
        public int? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public int? ModifyBy { get; set; }
        public DateTime? ModifyDate { get; set; }


        public string? ApproverRemarks { get; set; }

        public DateTime? ApprovalDate { get; set; }

        public DateTime? EMIStartDate { get; set; }
        [NotMapped]
        public bool CanApprove { get; set; }
        [ValidateNever]
        [NotMapped]
        public string EmployeeName { get; set; }
        [ValidateNever]
        [NotMapped]
        public string LoanTypeName { get; set; }
        [ValidateNever]
        public virtual Employee Employee { get; set; }

    }
}
