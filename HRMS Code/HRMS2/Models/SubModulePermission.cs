namespace HRMS2.Models
{
    public class SubModulePermission
    {
        public int ID { get; set; }
        public int RoleID { get; set; }
        public int SubModuleID { get; set; }
        public int ModuleID { get; set; }
        public int PermissionID { get; set; }
        public DateTime CreatedDate { get; set; }

        public virtual Role Role { get; set; }
        public virtual SubModule SubModule { get; set; }
        public virtual Permission Permission { get; set; }
    }

}
