using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class RecruitmentPlan
    {
        [Key]
        public int Id { get; set; }

        [ValidateNever]
        public string? RecruitmentPlanNumber { get; set; }

        public int? Company { get; set; }

        public string? RecruitmentType { get; set; }

        public int? SourceCountry { get; set; }

        //public string? RecruitmentAgencyName { get; set; }

        //public string? AgencyLicenseNo { get; set; }

        //public int? ExpectedMobilizationTime { get; set; }

        public int? DepartmentId {get; set;}

        public string? DepartmentName {get; set;}
        public string? LocationName {get; set;}
        public int? LocationId {get; set;}

        public int? Level {get; set;}

        public int? NoOfVacany {get; set;}

        public int? VacancyFulfilled {get; set;}

        public int? Balance { get; set;}
        public string? Qualification { get; set;}

        public int? QuotaAvailable { get; set; }        

        public DateOnly? FromDate { get; set; }
        
        public DateOnly? ToDate { get; set; }        

        public DateTime? CreatedDate { get; set; } = DateTime.Now;
    }
}