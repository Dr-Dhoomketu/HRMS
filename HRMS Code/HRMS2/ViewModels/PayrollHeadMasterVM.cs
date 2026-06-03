using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.ViewModels
{
    [Index(nameof(HeadName), IsUnique = true)]
    [Index(nameof(FormulaHeadName), IsUnique = true)]
    public class PayrollHeadMasterVM
    {
        public int PayrollHeadId { get; set; }
        [Required]
        [DisplayName("Head Code")]
        public string? HeadCode { get; set; }
        [Required]
        [DisplayName("Head Name")]
        public string? HeadName { get; set; }
        [Required]
        [DisplayName("Formula Head Name")]
        [RegularExpression(@"^[A-Za-z][A-Za-z0-9_]*$", ErrorMessage = "Formula Head Name must start with a letter and contain only letters, numbers, or underscores.")]
        public string? FormulaHeadName { get; set; }
        [Required]
        [DisplayName("Head Type")]
        public string? HeadType { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool IsActive { get; set; }
        public int CompanyId { get; set; }
        public int LocationId { get; set; }
        public bool isVisible { get; set; } = true;

        [DisplayName("Categories")]
        public List<int> SelectedCategoryIds { get; set; } = new();

        public IEnumerable<SelectListItem>? Companies { get; set; }
        public IEnumerable<SelectListItem>? Categories { get; set; }
        public IEnumerable<SelectListItem>? Locations { get; set; }

    }
}
