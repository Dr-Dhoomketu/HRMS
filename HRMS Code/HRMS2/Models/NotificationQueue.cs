using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class NotificationQueue
    {
        public int Id { get; set; }
        public string RuleId { get; set; }
        public int? DocumentTId { get; set; }
        public string DocumentType { get; set; }
        public int DocumentId { get; set; }
        public string Message { get; set; }
        public int RecipientId { get; set; }
        public string RecipientType { get; set; }
        public string Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? SentDate { get; set; }
        public bool IsPopupShown { get; internal set; }
    }
}
