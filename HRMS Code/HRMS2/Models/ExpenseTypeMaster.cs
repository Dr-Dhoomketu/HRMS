using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class ExpenseTypeMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ExpenseId { get; set; }

        [Required]
        [StringLength(50)]
        public string ExpenseCode { get; set; }  // e.g., EXP001

        [Required(ErrorMessage = "Expense Name is required")]
        [StringLength(100)]
        public string ExpenseName { get; set; }  // e.g., Travel, Food

        [StringLength(255)]
        public string? Description { get; set; }

        [Required]
        public bool IsReimbursable { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [Required]
        public DateTime CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        [Required]
        public int CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        [Required(ErrorMessage = "From Date is required")]

        [Column(TypeName = "date")]
        public DateTime? FromDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime? ToDate { get; set; }
        [Required(ErrorMessage = "Company is required")]
        [ForeignKey("Company")]
        [ValidateNever]
        public int Ref_CompanyId { get; set; }

        [Required(ErrorMessage = "Location is required")]
        [ForeignKey("Location")]
        [ValidateNever]
        public int Ref_LocationId { get; set; }
        [ValidateNever]
        public virtual CompanyMaster Company { get; set; }
        [ValidateNever]
        public virtual LocationMaster Location { get; set; }

    }
}
