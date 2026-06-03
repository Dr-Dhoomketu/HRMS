
using System;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class ExpenseAdvanceApprovalHistory
    {
        [Key]
        public int Id { get; set; }

        public int ExpenseAdvanceId { get; set; }

        public int ApproverUserId { get; set; }

        public int ApproverRoleId { get; set; }

        public string Action { get; set; }

        public DateTime ActionDate { get; set; } = DateTime.Now;
        public string ApproverRoleName { get; set; }

        public string Remarks { get; set; }
    }
}

