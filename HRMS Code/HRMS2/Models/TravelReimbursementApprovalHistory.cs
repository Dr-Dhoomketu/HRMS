namespace HRMS2.Models
{
    public class TravelReimbursementApprovalHistory
    {
        public int Id { get; set; }
        public int TravelReimbursementId { get; set; }
        public int ApproverRoleId { get; set; }
        public int ApprovedBy { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
        public DateTime ApprovedDate { get; set; }
    }
}
