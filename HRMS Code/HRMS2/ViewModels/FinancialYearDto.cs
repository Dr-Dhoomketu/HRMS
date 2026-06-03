using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.ViewModels
{
    public class FinancialYearDto
    {
        public int FinId { get; set; }
        public string? FinancialYearName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? CompanyName { get; set; }
        public string? LocationName { get; set; }
        public string? CountryName { get; set; }

        public bool IsActive { get; set; }
        
        public DateTime? CalendarYearStart { get; set; }

       
        public DateTime? CalendarYearEnd { get; set; }
    }
}
