using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class SkillJobBind
    {
        public int SkillId { get; set; }
        public SkillMaster? Skill {  get; set; }

        public int JobId { get; set; }
        [ForeignKey(nameof(JobId))]
        public Job? Job { get; set; }
    }
}