using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Asset
    {
        [Key]
        public int Id { get; set; }

        public int CompanyId { get; set; }
        public int LocationId { get; set; }

        [StringLength(50)]
        public string AssetCode { get; set; }

        [StringLength(100)]
        public string AssetName { get; set; }
        public int? AssetType { get; set; }
        [ForeignKey("AssetType")]
        public LookupDetail? AssetCategory { get; set; }

        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        public DateTime FromDate { get; set; } = DateTime.Now;

        public DateTime? ToDate { get; set; }

    }
}
