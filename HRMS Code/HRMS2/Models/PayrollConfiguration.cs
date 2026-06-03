using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Newtonsoft.Json;

namespace HRMS2.Models
{
    public class PayrollConfiguration
    {
        [Key]
        public int Id { get; set; }

        // The payroll head this configuration is for (global head)
        [Required]
        public int PayrollHeadId { get; set; }
        [JsonIgnore]
        [ValidateNever]
        public PayrollHead? PayrollHead { get; set; }

        // One configuration per payroll head (enforced by UI/uniqueness if desired)
        public ICollection<PayrollConditionSet> ConditionSets { get; set; } = new List<PayrollConditionSet>();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
