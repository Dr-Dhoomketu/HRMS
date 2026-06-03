
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    namespace HRMS2.Models
    {
        public class KRAApprovalHistory
        {
            [Key]
            public int Id { get; set; }

            // 🔹 KRA Reference
            public int KRAId { get; set; }

            [ForeignKey("KRAId")]
            public KRAEntry? KRA { get; set; }

            // 🔹 Who Approved
            public int ApproverUserId { get; set; }

            public int ApproverRoleId { get; set; }

            public string? ApproverRoleName { get; set; }

            // 🔹 Action
            public string Action { get; set; } // Approve / SendBack

            public string? Remarks { get; set; }

            // 🔹 Date
            public DateTime ActionDate { get; set; } = DateTime.Now;
        }
    }

