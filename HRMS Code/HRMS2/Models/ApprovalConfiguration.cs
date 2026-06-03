using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ApprovalConfiguration
    {
        [Key]
        public int ConfigId { get; set; }

        public int CompanyId { get; set; }
        public int CorporateId { get; set; }
        public int LocationId { get; set; }
        public int ApprovalTypeId { get; set; }

        public int EmployeeCategoryT1 { get; set; }
        public string? EmployeeCategoryT2 { get; set; }

        [ValidateNever]
        public string? Category { get; set; }


        public string? ApproverT1Roles { get; set; }
        public string? ApproverT2Roles { get; set; }

        public string? ApproverT1Json { get; set; }
        public string? ApproverT2Json { get; set; }

        public int? ApproverT1OverrideRoleId { get; set; }
        public int? ApproverT2OverrideRoleId { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
        [ValidateNever]
        public int CreatedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }


        [NotMapped]
        public string CompanyName { get; set; }

        [NotMapped]
        public string CorporateName { get; set; }

        [NotMapped]
        public string LocationName { get; set; }

        [NotMapped]
        public string? ApprovalTypeName { get; set; }

        public string? AccessScope { get; set; }

    }
}
