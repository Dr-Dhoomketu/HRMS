using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS2.ViewModels
{
    public class DeductionTemplatePageViewModel
    {
        public int CompanyId { get; set; }
        public int LocationId { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        public IFormFile ExcelFile { get; set; }

        public List<SelectListItem> Companies { get; set; }
        public List<SelectListItem> Locations { get; set; }

        // 🔥 GRID DATA
        public List<DeductionGridRow> UploadedDeductions { get; set; } = new();
    }

    public class DeductionGridRow
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string HeadName { get; set; }
        public decimal Amount { get; set; }
    }
}


