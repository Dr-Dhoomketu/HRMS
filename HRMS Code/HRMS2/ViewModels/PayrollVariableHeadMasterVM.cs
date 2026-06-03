using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS2.ViewModels
{
    public class PayrollVariableHeadMasterVM
    {
        public int Id { get; set; }
        [Required]
        [DisplayName("Head Code")]
        public string? HeadCode { get; set; }
        [Required]
        [DisplayName("Head Name")]
        public string? HeadName { get; set; }
        [Required]
        [DisplayName("Deduction Type")]
        public string? DeductionType { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool IsActive { get; set; }
        public int CompanyId { get; set; }
        public int LocationId { get; set; }

        [DisplayName("Categories")]
        public List<int> SelectedCategoryIds { get; set; } = new();

        public IEnumerable<SelectListItem>? Companies { get; set; }
        public IEnumerable<SelectListItem>? Categories { get; set; }
        public IEnumerable<SelectListItem>? Locations { get; set; }

    }
}
