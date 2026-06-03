using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS2.ViewModels
{
    public class DeductionUploadViewModel
    {
        public int CompanyId { get; set; }
        public int LocationId { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }

        public IFormFile ExcelFile { get; set; }

        public List<SelectListItem> Companies { get; set; } = new();
        public List<SelectListItem> Locations { get; set; } = new();
    }
}
