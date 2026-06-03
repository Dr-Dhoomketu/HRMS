using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class SkillMaster
    {
        [Key]
        public int Id { get; set; }
        [Display(Name="Skill Name")]
        public string Name { get; set; }
        public string? Description { get; set; }
        [Display(Name = "Skill Type")]
        public string? SkillType { get; set; }
    }
}
