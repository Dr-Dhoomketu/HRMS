using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Newtonsoft.Json;

namespace HRMS2.Models
{
    public class PayrollCondition
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PayrollConditionSetId { get; set; }

        [Required]
        [StringLength(20)]
        public string CriteriaScope { get; set; } = "Employee"; // Employee | Payroll

        [Required]
        public string Field { get; set; } = string.Empty; // e.g., Designation, Age, DateOfJoining, Gross

        [Required]
        public string ConditionType { get; set; } = "="; // =, !=, >, <, Between, In, Contains

        public string? FromValue { get; set; }  // string to allow numbers, dates, text
        public string? ToValue { get; set; }    // optional for open range like 5-_
    }
}