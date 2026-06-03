using Microsoft.EntityFrameworkCore.Migrations;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class InterviewEvaluation
    {
        [Key]
        public int Id { get; set; }


        public string? CandidateName { get; set; }

        public string? JobId { get; set; }
        // ✅ NEW FIELDS (TOP SECTION)
        public string? ExperienceMatch { get; set; }
        public string? TradeTestResult { get; set; }

        public string? KnowledgeType { get; set; }   // NEW
        public string? KnowledgeLevel { get; set; }  // NEW

        public string? SkillFit { get; set; }        // NEW
        public string? CulturalFit { get; set; }     // NEW

        public string? Remarks { get; set; }
        public string? Recommended { get; set; }

        public DateTime? CreatedDate { get; set; } = DateTime.Now;

        public DateOnly? JoiningDate { get; set; }
        public int? EmployeeId { get; set; }

        // ✅ ROUNDS
        public List<InterviewRound> Rounds { get; set; }
    }
}






