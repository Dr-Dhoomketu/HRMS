using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class NotificationRule
    {
        public int Id { get; set; }

        public int CompanyId { get; set; }
        public int? LocationId { get; set; }


        [Display(Name = "Rule ID")]
        public string? RuleId { get; set; }

        [Required]
        [Display(Name = "Rule Name")]
        public string RuleName { get; set; }

        [Required]
        [Display(Name = "Document Type")]
        public string DocumentType { get; set; }

        public int? DocumentTId { get; set; }

        public int? RecipientId { get; set; }

        [Display(Name = "Rule Scope")]
        public string RuleScope { get; set; }

        [Display(Name = "Statuses")]
        public string Statuses { get; set; }

        [Display(Name = "Recipient Type")]
        public string RecipientType { get; set; }

        [Display(Name = "Frequency Type")]
        public string FrequencyType { get; set; }

        [Display(Name = "Interval Value")]
        public int? IntervalValue { get; set; }

        [Display(Name = "Interval Unit")]
        public string IntervalUnit { get; set; }

        [Display(Name = "Repeat Count")]
        public int? RepeatCount { get; set; }

        [Display(Name = "Delay Hours")]
        public int? DelayHours { get; set; }

        [Display(Name = "Channels")]
        public string Channels { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; }

        [Display(Name = "Created By")]
        public string? CreatedBy { get; set; }

        [Display(Name = "Created Date")]
        public DateTime? CreatedDate { get; set; } = DateTime.Now;

        [NotMapped]
        [ValidateNever]
        public string? DocumentName { get; set; }
    }
}


