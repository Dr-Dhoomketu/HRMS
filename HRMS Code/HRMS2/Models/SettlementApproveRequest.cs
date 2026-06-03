namespace HRMS2.Models
{
    public class SettlementApproveRequest
    {
        public int id { get; set; }
        public string status { get; set; }
        public string remarks { get; set; }
    }

    public class ApproverRoleLevel
    {
        public int RoleID { get; set; }
        public int Level { get; set; }
    }

}
