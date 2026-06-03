using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;

namespace HRMS2.Models
{
    [Table("RolePermission")]
    public class RolePermission
    {
        [Key]
        public int PermissionID { get; set; }

        [ForeignKey("Role")]
        public int RoleID { get; set; }

        // ✅ Only ONE navigation property
        public Role Role { get; set; }

        public bool CanEditRoleName { get; set; } = true;

        public bool CanEditRoleCode { get; set; } = true;

        public bool CanEditDescription { get; set; } = true;

        [StringLength(50)]
        public string? CreatedBy { get; set; }

        public DateTime? CreatedDate { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }


    }
}
