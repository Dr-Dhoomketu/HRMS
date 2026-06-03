using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class Notification
    {
        [Key]
        public int NotificationId { get; set; }

        public string Title { get; set; }
        public string Message { get; set; }

        public string EmployeeId { get; set; }
        public string EmployeeName { get; set; }

        public int CompanyId { get; set; }
        public int? LocationId { get; set; }


        public string ChangedByUserId { get; set; }
        public string ChangedByUserName { get; set; }

        public DateTime CreatedOn { get; set; }
        public bool IsRead { get; set; }

        public string ActionType { get; set; }
    }

}