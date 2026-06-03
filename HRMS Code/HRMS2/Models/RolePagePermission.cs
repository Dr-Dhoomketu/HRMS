using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Table("RolePagePermissions")]
    public class RolePagePermission
    {
        [Key]
        [Column("ID")]
        public int ID { get; set; }

        public int? RoleID { get; set; }

        [ForeignKey("Page")]
        public Guid? PageID { get; set; }

        [ForeignKey("Modules")]
        public int ModuleID { get; set; }

        [ForeignKey("Permission")]
        public int? PermissionID { get; set; }

        public DateTime CreatedDate { get; set; }

        [ForeignKey("SubModule")]
        public int SubModuleID { get; set; }

        public SubModule? SubModule { get; set; }

        // These are just for permission UI display
        [NotMapped]
        public List<Permission> AllPermissions { get; set; }

        [NotMapped]
        public List<Page> AllPages { get; set; }

        public Role Role { get; set; }
        public Page Page { get; set; }
        public Permission PermissionName { get; set; }


    }
}
