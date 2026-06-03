using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class LoggedInUserVM
    {
        [Key]
        public int id { get; set; }
     
        public int RoleId { get; set; }
        public int CompanyId { get; set; }
        public int? LocationId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }

     


    
}
}
