using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.ViewModels
{
    public class DesignationViewModel
    {
        [Required(ErrorMessage = "Please select a company.")]
        [Display(Name = "Company")]
        [ValidateNever]
        public int CompanyId { get; set; }   // make nullable so required works

        [Required(ErrorMessage = "Please select a location.")]
        [Display(Name = "Location")]
        [ValidateNever]
        public int LocationId { get; set; }  // make nullable so required works

        [StringLength(50)]
        [Display(Name = "Designation Code")]
        public string DesignationCode { get; set; }

        [Required(ErrorMessage = "Designation Name is required.")]
        [StringLength(100)]
        [Display(Name = "Designation Name")]
        public string DesignationName { get; set; }

        [Required(ErrorMessage = "Designation Level is required.")]
        [Display(Name = "Level")]
        public int? Level { get; set; }

        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        [Required(ErrorMessage = "From Date is mandatory")]

        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        [ValidateNever]
        public List<SelectListItem> Companies { get; set; }

        [ValidateNever]
        public List<SelectListItem> Locations { get; set; }
        public int DesigId { get;  set; }
    }
}
