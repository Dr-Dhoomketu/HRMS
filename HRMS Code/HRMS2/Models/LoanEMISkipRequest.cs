using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class LoanEMISkipRequest
    {
        public int Id { get; set; }
        public int LoanId { get; set; }
        public int EmployeeId { get; set; }

        public int SkipMonth { get; set; }
        public int SkipYear { get; set; }

        public string Reason { get; set; }

        public string Status { get; set; } = "Pending";

        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? ApprovalDate { get; set; }
        [NotMapped]
        public bool CanApprove { get; set; }
    }
}
