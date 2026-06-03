using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Module
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ModuleID { get; set; }

        [Required]
        [StringLength(100)]
        public string ModuleName { get; set; }

        [StringLength(100)]
        public string ModuleIcon { get; set; }

        public int? ModuleOrder { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime? CreatedDate { get; set; } = DateTime.Now;

        public ICollection<SubModule> SubModules { get; set; } = new List<SubModule>();

    }

    public class SubModule
    {
        public int SubModuleID { get; set; }
        public int ModuleID { get; set; }
        public string? SubModuleName { get; set; }
        public string? SubModuleIcon { get; set; }
        public int SubModuleOrder { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public string? ModifiedBy { get; set; }

        public Module? Module { get; set; }

        public ICollection<Page> Pages { get; set; } = new List<Page>();
    }

}

