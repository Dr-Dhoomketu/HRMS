using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS2.Models
{
    public class ShiftPlannerVM
    {
        public int CompanyId { get; set; }
        public int LocationId { get; set; }

        public string PlanType { get; set; }
        public int? Month { get; set; }
        public int? Year { get; set; }
        public DateTime? WeekFromDate { get; set; }

        public int? Department { get; set; }   // ✅ OPTIONAL (ID)

        public List<SelectListItem> Companies { get; set; } = new();
        public List<SelectListItem> Locations { get; set; } = new();
        public List<SelectListItem> Departments { get; set; } = new();
        public List<SelectListItem> Months { get; set; } = new();
        public List<SelectListItem> Years { get; set; } = new();
        public List<SelectListItem> ActiveShifts { get; set; } = new();

        public List<DateTime> Dates { get; set; } = new();
        public List<EmployeeShiftRow> Rows { get; set; } = new();
    }
}
