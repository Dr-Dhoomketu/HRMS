using HRMS2.Models;

namespace HRMS2.ViewModels
{
    public class NumberSeriesListViewModel
    {
        // Search criteria
        public int? SearchCompanyId { get; set; }
        public int? SearchLocationId { get; set; }

        // Master
        public NumberSeriesMaster NumberSeriesMaster { get; set; } = new();

        // Deleted child ids (same as before)
        public string? DeletedIds { get; set; } = "";

        // For backward compatibility with your existing Razor table code
        public List<NumberSeries> Items
        {
            get => NumberSeriesMaster.NumberSeriesPatterns;
            set => NumberSeriesMaster.NumberSeriesPatterns = value ?? new List<NumberSeries>();
        }
    }

}
