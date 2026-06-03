using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.ViewModels
{
    public class GradeViewModel
    {
        public int GradeId { get; set; }

        [Required(ErrorMessage = "Please select a company")]
        public int? CompanyId { get; set; }
        public List<SelectListItem> Companies { get; set; } = new();

        [Required(ErrorMessage = "Please select a location")]
        public int? LocationId { get; set; }
        public List<SelectListItem> Locations { get; set; } = new();

        [Required(ErrorMessage = "Please select a designation")]
        public int? Ref_DesignationId { get; set; }
        public List<SelectListItem> Designations { get; set; } = new();

        [Required]
        public string GradeCode { get; set; } = string.Empty;

        [Required]
        public string GradeName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Grade Level is required")]
        public int GradeLevel { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        [Required(ErrorMessage = "From Date is required")]
        [DataType(DataType.Date)]
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

}
