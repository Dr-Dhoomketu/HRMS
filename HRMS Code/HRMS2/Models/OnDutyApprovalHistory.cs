using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Models
{
    public class OnDutyApprovalHistory
    {
            public int Id { get; set; }

            public int OnDutyId { get; set; }

            public string ApproverUsername { get; set; }

            public int? ApproverRoleId { get; set; }

            public string ApproverRoleName { get; set; }

            public int? Level { get; set; }   // L1, L2, HR etc.

            public string Action { get; set; }   // "Approved", "Rejected", "Pending"

            public string Remarks { get; set; }

            public DateTime ActionDate { get; set; } = DateTime.UtcNow;

            // Navigation
            [ValidateNever]
            public OnDuty OnDuty { get; set; }
        }
    }
