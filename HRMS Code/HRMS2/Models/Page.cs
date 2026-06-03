using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Page
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)] // Will be overridden for Guid in migration
        public Guid PageID { get; set; } = Guid.NewGuid(); // Matches DEFAULT (newid())

        public int SubModuleID { get; set; }

        [Required]
        [StringLength(100)]
        public string PageName { get; set; }

        [Required]
        [StringLength(200)]
        public string PageURL { get; set; }

        public int? PageOrder { get; set; }

        public bool? IsActive { get; set; } = true; // Matches DEFAULT ((1))

        [Column(TypeName = "datetime")]
        public DateTime? CreatedDate { get; set; } = DateTime.Now; // Matches DEFAULT (getdate())

        // Navigation property
        //[ForeignKey(nameof(ModuleID))]
        //public virtual Module Module { get; set; }

        public SubModule? SubModule { get; set; }

    }
}
