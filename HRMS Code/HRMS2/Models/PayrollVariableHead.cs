using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class PayrollVariableHead
    {
        [Key]
        public int Id { get; set; }

        public int CompanyId { get; set; }
        public CompanyMaster? Company { get; set; }

        public int LocationId { get; set; }
        public LocationMaster? Location { get; set; }
        [Required]
        [Display(Name = "Head Code")]
        public string? HeadCode { get; set; }
        [Required]
        [Display(Name = "Head Name")]
        public string? HeadName { get; set; }
        [Required]
        [Display(Name = "Deduction Type")]
        public string? DeductionType { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? FromDate { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? ToDate { get; set; }

        public int CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }

        public int? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public bool IsActive { get; set; }
        public ICollection<PayrollHeadCategoryBind> CategoryBinds { get; set; }

    }
}