using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class CandidateInfoViewModel
    {
        public CandidateInfo Candidate { get; set; } = new CandidateInfo();

        public List<VisaStageMaster> VisaStages { get; set; } = new List<VisaStageMaster>();

        [Required(ErrorMessage = "Please upload document")]
        public IFormFile? DocumentUpload { get; set; }


        public List<CandidateVisaStage> SelectedStages { get; set; } = new();
    }
}
