namespace HRMS2.Models
{
    public class CandidateOnboardingStage
    {
        public int Id { get; set; }

        public int CandidateOnboardingId { get; set; }

        public int StageId { get; set; }

        public int? Status { get; set; }

        public string Remark { get; set; }
    }
}
