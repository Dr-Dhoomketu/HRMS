using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class CandidateOnboarding
    {
        public int Id { get; set; }

        public int? CandidateId { get; set; }

        [Required]
        public string FullName { get; set; }

        public int? Experience { get; set; } 

        public string Gender { get; set; }


        public string OfferStatus { get; set; }

        public string Remarks { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [NotMapped]
        public List<OnboardingStageMaster>? OnboardingStages { get; set; }

        [NotMapped]
        public List<CandidateOnboardingStage>? SelectedStages { get; set; }
    }
}