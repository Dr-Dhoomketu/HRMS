namespace HRMS2.Models
{
    public class NotificationRuleVM
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }

        public int? LocationId { get; set; }
        public int? RecipientId { get; set; }
        public string? CreatedBy { get; set; }
        public int? RuleId { get; set; }
        public DateTime? CreatedDate { get; set; }


        public List<NotificationRule> Rules { get; set; } = new List<NotificationRule>();

    }
}
