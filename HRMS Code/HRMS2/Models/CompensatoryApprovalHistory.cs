using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Models
{
    public class CompensatoryApprovalHistory
    {
        public int Id { get; set; }

        public int CompensatoryId { get; set; }   

        public string ApproverUsername { get; set; }   

        public int? ApproverRoleId { get; set; }

        public string ApproverRoleName { get; set; }

        public int? Level { get; set; }   // L1, L2, HR etc.

        public string Action { get; set; }   // "Approved", "Rejected", "Pending"

        public string Remarks { get; set; }

        public DateTime ActionDate { get; set; } = DateTime.UtcNow;

        // Navigation
        [ValidateNever]
        public Compensatory Compensatory { get; set; }
    }


}
