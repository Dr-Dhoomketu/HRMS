using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class InterviewRound
    {
        [Key]
        public int Id { get; set; }

        public int? InterviewEvaluationId { get; set; }

        public int? RoundNumber { get; set; }

        public string? InterviewerName { get; set; }

        public int? TechnicalScore { get; set; }
        public int? CommunicationScore { get; set; }

        public string? RoundStatus { get; set; }

        public string? Remarks { get; set; }
    }
}



//using System.ComponentModel.DataAnnotations;

//namespace HRMS2.Models
//{
//    public class InterviewRound
//    {
//        [Key]
//        public int Id { get; set; }

//        public int InterviewEvaluationId { get; set; }

//        public int RoundNumber { get; set; }

//        public string InterviewerName { get; set; }

//        public int? TechnicalScore { get; set; }
//        public int? CommunicationScore { get; set; }

//        public string RoundStatus { get; set; } // Pending / Selected / Rejected

//        public string Remarks { get; set; }
//    }
//}