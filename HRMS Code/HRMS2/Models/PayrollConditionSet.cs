using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace HRMS2.Models
{
    public class PayrollConditionSet
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PayrollConfigurationId { get; set; }

        // Combine all conditions in this set using AND/OR
        [Required]
        [StringLength(3)]
        public string CombineOperator { get; set; } = "AND";

        // Result type for this set
        [Required]
        [StringLength(20)]
        public string ResultType { get; set; } = "Fixed"; // Fixed | Percentage | Formula
        [Precision(18, 2)]
        public decimal? FixedValue { get; set; }
        public string? FormulaExpression { get; set; }
        public int Prioriy { get; set; } = 1;

        // Conditions inside this set
        public ICollection<PayrollCondition>? Conditions { get; set; }
    }
}
