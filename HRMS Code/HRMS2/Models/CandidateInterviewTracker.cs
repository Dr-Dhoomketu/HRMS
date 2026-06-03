using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class CandidateInterviewTracker
    {
        [Key]
        public int Id { get; set; }

        public int? JobVacancyId { get; set; }

        public string? JobCode { get; set; }
        public string? JobName { get; set; }

        public int? RecruitmentPlanId { get; set; }
        public string? RecruitmentPlanNumber { get; set; }

        public int? QuotaAvailable { get; set; }



        public string? CandidateName { get; set; }

        // Language
        public string? Language { get; set; }

        public string? Nationality { get; set; }

        public string? PassportNo { get; set; }

        [DataType(DataType.Date)]
        public DateTime? IssueDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ExpiryDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DOB { get; set; }

        public int? ExperienceYears { get; set; }

        public string? Qualification { get; set; }

        public string? Reference { get; set; }

        public decimal? ExpectedSalary { get; set; }

        public string? Round1Status { get; set; }

        public string? Round2Status { get; set; }

        public string? Remarks { get; set; }

        public string? FinalStatus { get; set; }

        public string? Selected { get; set; }

        public string? DocumentPath { get; set; }

        [NotMapped]
        public IFormFile? DocumentFile { get; set; }

        public DateTime? CreatedDate { get; set; } = DateTime.Now;


        // ✅ ADD THIS
        public int? CandidateShortlistId { get; set; }
    }
}

