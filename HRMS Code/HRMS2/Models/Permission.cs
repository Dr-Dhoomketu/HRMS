using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    [Table("Permissions")]
    public class Permission
    {
        [Column("PermissionID")]
        public int PermissionID { get; set; }
        public string? PermissionName { get; set; }
    }
}
