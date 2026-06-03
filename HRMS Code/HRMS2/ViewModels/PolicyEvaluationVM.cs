using HRMS2.Models;

namespace HRMS2.ViewModels
{
    public class PolicyEvaluationVM
    {
        public int PolicyId { get; set; }
        public int ConditionId { get; set; }
        public string? SelectionCriteria { get; set; }
        public decimal? MinimumHoursToApply { get; set; }
        public decimal? MaximumHoursAllowed { get; set; }
        public decimal? Value { get; set; }
        public ApplicableShiftResultVM Shift { get; set; } = null!;
    }

}
