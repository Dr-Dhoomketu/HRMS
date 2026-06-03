//using Microsoft.AspNetCore.Mvc.Rendering;
//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace HRMS2.Models
//{
//    [Table("vw_RolePagePermissions")]
//    public class RolePagePermissionView
//    {
//        [Key]
//        public int ModuleID { get; set; }
//        public string ModuleName { get; set; }

//        public int SubModuleID { get; set; }
//        public string SubModuleName { get; set; }

//        public Guid PageID { get; set; }
//        public string PageName { get; set; }

//        public int RoleID { get; set; }
//        public string RoleName { get; set; }

//        public int PermissionID { get; set; }
//        [NotMapped]
//        public List<Permission> AllPermissions { get; set; }

//        [NotMapped]
//        public List<Page> AllPages { get; set; }

//        public Role Role { get; set; }
//        public Page Page { get; set; }
//        public Permission PermissionName { get; set; }

//        [NotMapped]
//        public List<Module> Modules { get; set; }

//    }
//}


using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Table("vw_RolePagePermissions")]
    public class RolePagePermissionView
    {
        [Key]
        public int ModuleID { get; set; }
        public string ModuleName { get; set; }

        public int SubModuleID { get; set; }
        public string SubModuleName { get; set; }

        public Guid? PageID { get; set; }
        public string PageName { get; set; }

        public int RoleID { get; set; }
        public string RoleName { get; set; }

        public int PermissionID { get; set; }
        [NotMapped]
        public List<Permission> AllPermissions { get; set; }

        [NotMapped]
        public List<Page> AllPages { get; set; }

        public Role Role { get; set; }
        public Page Page { get; set; }
        public Permission PermissionName { get; set; }

        [NotMapped]
        public List<Module> Modules { get; set; }

        public SelectList RolesList { get; set; }
        public SelectList ModulesList { get; set; }
        public SelectList SubModulesList { get; set; }

    }
}
