using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class DesignationMaster
    {
        public int DesigId { get; set; }
        public string DesignationCode { get; set; }
        public string DesignationName { get; set; }
        public int? Level { get; set; }
        public bool IsActive { get; set; }
        public string? Description { get; set; }
        public DateTime? FromDate { get; set; }
        [ValidateNever]
        public DateTime? ToDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }

        // ✅ These match your DB columns
        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }

        // ✅ Navigation properties with proper FK mapping
        [ForeignKey(nameof(Ref_CompanyId))]
        public virtual CompanyMaster Company { get; set; }

        [ForeignKey(nameof(Ref_LocationId))]
        public virtual LocationMaster Location { get; set; }
        public DateTime? ModifiedDate { get; internal set; }
        public int? ModifiedBy { get; internal set; }
    }
}
