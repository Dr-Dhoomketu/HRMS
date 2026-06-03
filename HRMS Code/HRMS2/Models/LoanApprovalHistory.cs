using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class LoanApprovalHistory
    {
        [Key]
        public int Id { get; set; }

        //  FK to Loan
        [Required]
        public int LoanId { get; set; }

        [ForeignKey("LoanId")]
        public EmployeeLoanApplication Loan { get; set; }

        //  Who approved/rejected
        public int ApproverUserId { get; set; }

        public int ApproverRoleId { get; set; }

        public string ApproverRoleName { get; set; }

        // Action

        public int? SkipRequestId { get; set; }
        [Required]
        public string Action { get; set; }   // Approved / Rejected / SendBack

        public string Remarks { get; set; }

        public DateTime ActionDate { get; set; } = DateTime.UtcNow;
        public string ApprovalType { get; set; }


    }
}