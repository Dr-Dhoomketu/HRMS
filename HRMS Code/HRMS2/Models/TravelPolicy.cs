using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class TravelPolicy
    {
        [Key]
        public int Id { get; set; }
        [ValidateNever]
        public string PolicyName { get; set; }
        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }

        public DateTime EffectiveFrom { get; set; }
        public DateTime EffectiveTo { get; set; }

        public int DesignationId { get; set; }   
        public int CityCategoryId { get; set; }     

        // FOOD (MIN/MAX)
        public decimal? BreakfastMax { get; set; }

        public decimal? LunchMax { get; set; }

        public decimal? DinnerMax { get; set; }


        public decimal? StayMax { get; set; }

        // LOCAL TRAVEL
        public decimal? TwoWheelerRate { get; set; } 
        public decimal? FourWheelerRate { get; set; }

      
        public decimal? TravelMax { get; set; }
        public decimal? AdvanceAmount { get; set; }

        // TRAVEL MODE
        public bool IsTrainAllowed { get; set; }
        public string? TrainType { get; set; }        

        public bool IsFlightAllowed { get; set; }

        public bool IsBusAllowed { get; set; }

        [ForeignKey("Ref_CompanyId")]
        public CompanyMaster Company { get; set; }

        [ForeignKey("Ref_LocationId")]
        public LocationMaster Location { get; set; }

        [ForeignKey("DesignationId")]
        public DesignationMaster Designation { get; set; }

        

    }
}
