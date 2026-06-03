using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class PolicyCondition
    {
        [Key]
        public int ConditionId { get; set; }

        public int PolicyId { get; set; }
        public PolicyMaster? Policy { get; set; }
        [Required(ErrorMessage = "Selection Criteria is required")]
        public string SelectionCriteria { get; set; }

        public string? Days { get; set; }
        [Precision(18, 2)]
        public decimal? MinRange { get; set; }
        [Precision(18, 2)]
        public decimal? MaxRange { get; set; }
        [Precision(18, 2)]
        public decimal? Value { get; set; }

        public int? PolicyTypeHours { get; set; }

        //public virtual PolicyMaster PolicyMaster { get; set; }
    }

}
