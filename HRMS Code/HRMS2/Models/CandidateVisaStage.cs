using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Models
{
    public class CandidateVisaStage
    {
        public int Id { get; set; }

        public int? CandidateId { get; set; }

        [ValidateNever]
        public CandidateInfo Candidate { get; set; }

        public int? StageId { get; set; }

        [ValidateNever]
        public VisaStageMaster Stage { get; set; }

        public int Status { get; set; } // 1 = Accept, 0 = Reject

        public string? Remark { get; set; }
    }
}

