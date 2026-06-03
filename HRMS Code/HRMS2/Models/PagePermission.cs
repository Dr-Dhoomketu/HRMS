namespace HRMS2.Models
{
    public class PagePermission
    {
        public int ID { get; set; }
        public int RoleID { get; set; }
        public Guid PageID { get; set; }
        public int PermissionID { get; set; }
        public int ModuleID { get; set; }
        public int SubModuleID { get; set; }
        public DateTime CreatedDate { get; set; }

        public virtual Role Role { get; set; }
        public virtual Page Page { get; set; }
        public virtual Permission Permission { get; set; }
    }

    public class PagePermissionViewModel
    {
        public int RoleID { get; set; }
        public List<PagePermissionItem> Permissions { get; set; }
    }

    public class PagePermissionItem
    {
        public Guid PageID { get; set; }
        public List<int> SelectedPermissions { get; set; }
    }

}
