using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class PayrollHead
    {
        [Key]
        public int Id { get; set; }

        public int CompanyId { get; set; }
        public CompanyMaster? Company { get; set; }

        public int LocationId { get; set; }
        public LocationMaster? Location { get; set; }
        [Required]
        [DisplayName("Head Code")]
        public string? HeadCode { get; set; }
        [Required]
        [DisplayName("Head Name")]
        public required string HeadName { get; set; }
        [Required]
        [DisplayName("Formula Head Name")]
        public required string FormulaHeadName { get; set; }
        [Required]
        public required string HeadType { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? FromDate { get; set; }
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? ToDate { get; set; }

        public int CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }

        public int? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public bool IsActive { get; set; }

        public bool IsVisible { get; set; } = true;
        public ICollection<PayrollHeadCategoryBind> CategoryBinds { get; set; }

    }
}