
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.ViewModels
{
    public class DocumentViewModel
    {
        public int DocumentId { get; set; }

        public string DocumentCode { get; set; }

        [Required(ErrorMessage = "Please enter Document Name.")]
        public string DocumentName { get; set; }

    
        public string? DocumentType { get; set; }

       
        public string? FileName { get; set; }
        public string? FilePath { get; set; }

        [Required(ErrorMessage = "Please select a company.")]
        //  public int? CompanyId { get; set; }
        public int? CompanyId { get; set; }
        [Required(ErrorMessage = "Please select a location.")]
        public int? LocationId { get; set; }

        public bool IsMandatory { get; set; }
        public bool IsActive { get; set; }

        [Required(ErrorMessage = "Please enter From date.")]
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        public List<SelectListItem> Companies { get; set; } = new();
        public List<SelectListItem> Locations { get; set; } = new();
    }
}
