using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class TravelPolicyDetail
    {
        [Key]
        public int Id { get; set; }

        public int PolicyId { get; set; }   // FK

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

        [ForeignKey("PolicyId")]
        public TravelPolicyHeader Header { get; set; }
    }
}
