using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
	public class MISApprovalHistory
	{
		[Key]
		public int Id { get; set; }

		public int MISId { get; set; }

		public int ApproverUserId { get; set; }

		public int ApproverRoleId { get; set; }

		public string? ApproverRoleName { get; set; }

		public string Action { get; set; }

		public string? Remarks { get; set; }

		public DateTime ActionDate { get; set; }
	}
}
