using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Models
{
    public class NumberSeries
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int NumberSeriesId { get; set; }


        [ForeignKey("NumberSeriesMaster")]
        public int NumberSeriesMasterId { get; set; }

        [Required]
        [Display(Name = "Field")]
        [Column(TypeName = "nvarchar(100)")]
        public string FieldName { get; set; } = null!;

        [Display(Name = "Financial Year")]
        public int? FinancialYear { get; set; }

        [Display(Name = "Prefix Text")]
        [Column(TypeName = "nvarchar(20)")]
        public string? PreText { get; set; }

        [Display(Name = "Postfix Text")]
        [Column(TypeName = "nvarchar(20)")]
        public string? PostText { get; set; }


        [Display(Name = "Display Format")]
        [Column(TypeName = "nvarchar(50)")]
        public string? DisplayFormat { get; set; }

        [Required]
        [Range(1, 10)]
        [Display(Name = "Padding (zeros)")]
        public int Padding { get; set; } = 4;

        [Required]
        [Display(Name = "Starting Seq")]
        public int StartingSeqNo { get; set; }

        [Display(Name = "Next Seq No")]
        public int NextSeqNo { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }
        public int? ModifiedBy { get; set; }

        // EF Core: row version for concurrency
        [Timestamp]
        public byte[]? RowVersion { get; set; }


        [ValidateNever]
        public NumberSeriesMaster NumberSeriesMaster { get; set; }
    }

}
