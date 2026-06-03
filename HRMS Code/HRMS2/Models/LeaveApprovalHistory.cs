// Models/LeaveApprovalHistory.cs
using System;

namespace HRMS2.Models
{
    public class LeaveApprovalHistory
    {
        public int Id { get; set; }
        public int LeaveId { get; set; }
        public int ApproverUserId { get; set; }
        public int? ApproverRoleId { get; set; }
        public string ApproverRoleName { get; set; }
        public int? Level { get; set; }
        public string Action { get; set; } // "Approved" or "Rejected"
        public string Remarks { get; set; }
        public DateTime ActionDate { get; set; } = DateTime.UtcNow;
    }
}
