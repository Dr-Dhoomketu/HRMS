using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class ApprovalRoleDetail
    {
        [Key]
        public int Id { get; set; }
        public int ApprovalConfigId { get; set; }
        public int RoleId { get; set; }
        public string? Level { get; set; }
        public string? Type { get; set; } // "T1" or "T2"
        public int? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
    }

}
