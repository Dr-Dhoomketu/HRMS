using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Table("LookupDetail")]
    public class LookupDetail
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Column("REF_LOOKUP_ID")]
        public int RefLookupId { get; set; }

        [Column("DETAIL_CODE")]
        [StringLength(50)]
        public string DetailCode { get; set; }

        [Column("DETAIL_NAME")]
        [StringLength(255)]
        public string DetailName { get; set; }

        [Column("DETAIL_VALUE")]
        [StringLength(255)]
        public string? DetailValue { get; set; }

        [Column("DETAIL_DESC")]
        [StringLength(500)]
        public string? DetailDesc { get; set; }

        [Column("STATUS")]
       
        public bool Status { get; set; }

        [Column("ENTRY_BY")]
        [StringLength(50)]
        [ValidateNever]
        public string? EntryBy { get; set; }

        [Column("ENTRY_DATE")]
        public DateTime? EntryDate { get; set; }

        [Column("MODIFIED_BY")]
        [StringLength(50)]
        [ValidateNever]
        public string? ModifiedBy { get; set; }

        [Column("MODIFIED_DATE")]
        public DateTime? ModifiedDate { get; set; }
        // --------------------------
        [ForeignKey("RefLookupId")]
        [ValidateNever]
        public virtual Lookup Lookup { get; set; }
    }
}
