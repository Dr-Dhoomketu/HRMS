namespace HRMS2.Models
{
    public class SettlementApprovalHistory
    {
        public int Id { get; set; }
        public int SettlementId { get; set; }
        public string ApproverUsername { get; set; }
        public int ApproverRoleId { get; set; }
        public string ApproverRoleName { get; set; }
        public string Action { get; set; }   // Approved / Rejected
        public string Remarks { get; set; }
        public DateTime ActionDate { get; set; }
    }

}
