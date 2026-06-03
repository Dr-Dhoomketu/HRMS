using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class JobVacancyRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string? JobCode { get; set; }

        [Required]
        public string JobTitle { get; set; }

        public int? CompanyId { get; set; }
        public string? CompanyName { get; set; }

        public int? LocationID { get; set; }
        public string? LocationName { get; set; }

        public int? CountryId { get; set; }
        public string? Country { get; set; }

        public int? DepartmentId { get; set; }
        public string? Department { get; set; }

        public int? NoOfVacancies { get; set; }


        public int? DesignationId { get; set; }

        public string? Designation { get; set; }

        public int? Level { get; set; }

        public string? ReplacementOrNew { get; set; }

        //public string BudgetApprovalNo { get; set; }

        //public string? SaudizationCategory { get; set; }

        public string? GenderRequirement { get; set; }

        //public string ContractType { get; set; }

        public int? RoundOfInterview { get; set; }

        public string? SalaryAndBenefits { get; set; }

        //public string AccommodationProvided { get; set; }

        //public string TransportationProvided { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ApplicationDeadline { get; set; }

        public string? JobSummary { get; set; }

        public DateTime? CreatedDate { get; set; } = DateTime.Now;

        public int? RecruitmentPlanId { get; set; }
        public string? RecruitmentPlanNumber { get; set; }
        public int? QuotaAvailable { get; set; }

        // ================== NEW FIELDS ==================

        // CTC Range
        public decimal? CTCMin { get; set; }
        public decimal? CTCMax { get; set; }

        // Benefits (Multi-select)
        public List<string>? Benefits { get; set; }

        // Replacement
        public int? ReplacementEmployeeId { get; set; }


        // Skills (Multi-select)
        public List<int>? SkillIds { get; set; }

        // Skill Proficiency
        public string? Proficiency { get; set; }

        // Budget Approved
        public bool? BudgetApproved { get; set; }

        public string? JobLocationType { get; set; }

        public decimal? Experience { get; set; }
        public decimal? RelevantExperience { get; set; }
    }
}
