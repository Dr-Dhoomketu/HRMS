namespace HRMS2.Models
{
    public class GatePassApprovalHistory
    {
        public int Id { get; set; }

        public int GatePassId { get; set; }   // GatePass table ka FK

        public string ApproverUsername { get; set; }   // e.g. domain\\user ya username

        public int? ApproverRoleId { get; set; }

        public string ApproverRoleName { get; set; }

        public int? Level { get; set; }   // Approval level (L1, L2, HR, etc.)

        public string Action { get; set; }   // "Approved", "Rejected", "Pending"

        public string Remarks { get; set; }

        public DateTime ActionDate { get; set; } = DateTime.UtcNow;

        // Optional: Navigation Property
        public GatePass GatePass { get; set; }
    }
}
