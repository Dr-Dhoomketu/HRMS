namespace HRMS2.ViewModels
{
    public class ApprovalConfigurationViewModel
    {
        public int ConfigId { get; set; }
        public string CompanyName { get; set; }
        public string CorporateName { get; set; }
        public string LocationName { get; set; }
        public string Category { get; set; }
        public int EmployeeCategory { get; set; }
        public int ApprovalTypeId { get; set; }
        public string ApproverT1Roles { get; set; }
        public string ApproverT2Roles { get; set; }
        public string ApproverT1RoleNames { get; set; }
        public string ApproverT2RoleNames { get; set; }
        public DateTime CreatedDate { get; set; }
    }

}
