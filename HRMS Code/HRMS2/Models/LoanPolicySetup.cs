
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class LoanPolicySetup
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int CompanyId { get; set; }


        public int? LocationId { get; set; }


        [Required]
        public int CategoryId { get; set; }

        [Required]
        public int LoanTypeId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal MaximumLoanAmount { get; set; }

        public int MinServiceMonths { get; set; } = 12;

        public int GapBetweenLoansMonths { get; set; } = 6;

        [Column(TypeName = "decimal(5,2)")]
        public decimal? DefaultInterestRate { get; set; }

        public bool IsActive { get; set; } = true;


        public int? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public int? ModifyBy { get; set; }
        public DateTime? ModifyDate { get; set; }
        [ValidateNever]
        [ForeignKey("CompanyId")]
        public CompanyMaster Company { get; set; }
        [ValidateNever]
        [ForeignKey("LocationId")]
        public LocationMaster Location { get; set; }
        [ValidateNever]
        [ForeignKey("CategoryId")]
        public CategoryMaster Category { get; set; }

        [ForeignKey("LoanTypeId")]
        [ValidateNever]
        public LookupDetail LoanType { get; set; }

        [NotMapped]
        [ValidateNever]
        public List<int> LocationIds { get; set; } = new();
    }
}

