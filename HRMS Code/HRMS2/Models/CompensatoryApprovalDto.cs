namespace HRMS2.Models
{
    public class CompensatoryApprovalDto
    {
        public int Id { get; set; }
        public string Status { get; set; }    // Approved / Rejected
        public string Remarks { get; set; }
    }

    public class OnDutyApprovalDto
    {
        public int Id { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
    }
    public class OverTimeApprovalDto
    {
        public int Id { get; set; }
        public string Status { get; set; }   // Approved / Rejected
        public string Remarks { get; set; }
    }
}
