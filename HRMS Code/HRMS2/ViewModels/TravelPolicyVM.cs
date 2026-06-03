using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.ViewModels
{
    public class TravelPolicyVM
    {
        public int PolicyId { get; set; }

        public string PolicyName { get; set; } = "Expense";

        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }

        public DateTime EffectiveFrom { get; set; }
        public DateTime EffectiveTo { get; set; }

        public int? DesignationId { get; set; }

        public decimal? SalaryMinRange { get; set; }
        public decimal? SalaryMaxRange { get; set; }

        public List<TravelPolicyRowVM> Rows { get; set; } = new();
    }

    public class TravelPolicyRowVM
    {
        public int Id { get; set; }
        public int CityCategoryId { get; set; }

        public decimal? BreakfastMax { get; set; }
        public decimal? LunchMax { get; set; }
        public decimal? DinnerMax { get; set; }
        public decimal? StayMax { get; set; }

        public decimal? TwoWheelerRate { get; set; }
        public decimal? FourWheelerRate { get; set; }

        public decimal? TravelMax { get; set; }
        public decimal? AdvanceAmount { get; set; }

        public bool IsTrainAllowed { get; set; }
        public string? TrainType { get; set; }
        public bool IsFlightAllowed { get; set; }
        public bool IsBusAllowed { get; set; }
    }

    public class TravelPolicyGroupVM
    {
        public int PolicyId { get; set; }

        public string PolicyName { get; set; }

        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }

        public int? DesignationId { get; set; }

        public decimal? SalaryMinRange { get; set; }
        public decimal? SalaryMaxRange { get; set; }

        public List<TravelPolicyRowVM> Rows { get; set; } = new();
    }
}
