using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ExpenseAdvance
    {
        [Key]
        public int Id { get; set; }

        public int EmpId { get; set; }


        public int Designation { get; set; }

        public int CityCategory { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal RequestedAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? ApprovedAmount { get; set; }

        // ✅ ADD THIS
        [StringLength(20)]
        public string ApprovalStatus { get; set; } = "Pending";

        [StringLength(50)]
        public int? CreatedBy { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [StringLength(50)]
        public int? ModifiedBy { get; set; }

        public DateTime? ModifiedDate { get; set; }
        public DateTime? AppliedDate { get; set; }
        [NotMapped]
        public bool CanApprove { get; set; }
        [NotMapped]
        [ValidateNever]
        public string EmployeeName { get; set; }

        [NotMapped]
        [ValidateNever]
        public string EmployeeCode { get; set; }

        [NotMapped]
        [ValidateNever]
        public string DesignationName { get; set; }

        [NotMapped]
        [ValidateNever]
        public string CityCategoryName { get; set; }
        [ValidateNever]
        [ForeignKey("EmpId")]
        public virtual Employee Employee { get; set; }
    }
}

