using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{

    [Index(nameof(CorporateCode), nameof(FromDate), IsUnique = true)]
    public class CorporateMaster
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CorporateId { get; set; }

        [Required]
        [StringLength(50)]
        public string? CorporateCode { get; set; }

        [Required]
        [StringLength(150)]
        public string? CorporateName { get; set; }

        [StringLength(255)]
        public string? CorporateLogo { get; set; }

        [Required]

        [Column(TypeName = "date")]
        public DateTime? FromDate { get; set; }

        [Column(TypeName = "date")]
        public DateTime? ToDate { get; set; }

        public bool IsActive { get; set; }

    }
}
