using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ModulePermission
    {
        [Key]
        public int ID { get; set; }

        // Role Foreign Key
        [Required]
        [ForeignKey("Role")]
        public int RoleID { get; set; }
        public virtual Role Role { get; set; }

        // Module Foreign Key
        [Required]
        [ForeignKey("Module")]
        public int ModuleID { get; set; }
        public virtual Module Module { get; set; }

        // Permission Foreign Key
        [Required]
        [ForeignKey("Permission")]
        public int PermissionID { get; set; }
        public virtual Permission Permission { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}
