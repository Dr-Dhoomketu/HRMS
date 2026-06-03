

using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        public int UserID { get; set; } = 0;

        public string? Username { get; set; }

        //[Required(ErrorMessage = "Password is required")]
        //[DataType(DataType.Password)]

        [Display(Name = "Password")]
        public string? Password { get; set; }

        [Display(Name = "Full Name")]
        public string? Name { get; set; }

        [Display(Name = "Department")]
        public int? Department { get; set; }

        [Display(Name = "Role Name")]
        public string? RoleName { get; set; }

        [EmailAddress]
        [Display(Name = "Email ID")]
        public string? Email { get; set; }

        [Phone]
        [Display(Name = "Mobile Number")]
        public string? MobileNumber { get; set; }

        //[Display(Name = "Reporting Manager")]
        //public string? ReportingManager { get; set; }

        [Display(Name = "Active Status")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created By")]
        public string? CreatedBy { get; set; }

        [Display(Name = "Created Date")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Modified By")]
        public string? ModifiedBy { get; set; }

        [Display(Name = "Modified Date")]
        public DateTime? ModifiedDate { get; set; }

        [Display(Name = "Role ID")]
        public int RoleId { get; set; }

        public Role? Role { get; set; }

        //public int IsTemporary { get; set; }

        //public DateTime? TempValidTill { get; set; }

        [ValidateNever]
        public string? CorporateCode { get; set; }

        [ForeignKey("CompanyMaster")]
        public int CompanyId { get; set; }

        
        public int? Locationid { get; set; }
        [NotMapped]
        public List<SelectListItem>? EmployeeList { get; set; }

        [NotMapped]
        public List<SelectListItem>? RoleList { get; set; }
        [NotMapped]
        public List<SelectListItem>? CompanyList { get; set; }

        [NotMapped]
        public List<SelectListItem>? LocationList { get; set; }

        [NotMapped]
        [ValidateNever]
        public List<SelectListItem> DepartmentList { get; set; }

    }

}