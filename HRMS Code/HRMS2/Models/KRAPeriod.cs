using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{

    public class KRAPeriod
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int Year { get; set; }

        [Required]
        [StringLength(100)]
        public string PeriodTitle { get; set; }

        [Required]
        public DateTime? PeriodStartDate { get; set; }

        [Required]
        public DateTime? PeriodEndDate { get; set; }

        [Required]
        public DateTime? KRAStartDate { get; set; }

        [Required]
        public DateTime? KRAEndDate { get; set; }

        
        public DateTime? ReviewStartDate { get; set; }

        public DateTime? ReviewEndDate { get; set; }

        //[ValidateNever]
        //public string? FilePath { get; set; }
        //[ValidateNever]
        //[NotMapped]
        //public IFormFile? UploadFile { get; set; }

        public int? MaxKRA { get; set; }

        [Required]
        public bool Status { get; set; }

        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }

        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }

        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        [ValidateNever]
        [ForeignKey("Ref_CompanyId")]
        public CompanyMaster Company { get; set; }

        [ValidateNever]
        [ForeignKey("Ref_LocationId")]
        public LocationMaster Location { get; set; }
    }
}
