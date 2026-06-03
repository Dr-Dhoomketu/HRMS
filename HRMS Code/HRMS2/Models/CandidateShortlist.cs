namespace HRMS2.Models
{
    public class CandidateShortlist
    {
        public int Id { get; set; }

        public int? ResumeId { get; set; }

        public string? JobCode { get; set; }

        public int? RecruitmentPlanId { get; set; }

        public string? CandidateName { get; set; }
         
        public decimal? Experience { get; set; }

        public int? Status { get; set; }

        public DateTime ShortlistedOn { get; set; }
    }
}
