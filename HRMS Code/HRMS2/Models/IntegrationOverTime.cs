   using HRMS2.Models;
    using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.ComponentModel.DataAnnotations;

    namespace HRMS2.Models
    {

    public class IntegrationOverTime
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        
        [Display(Name = "Employee")]
        public int EmployeeId { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedById { get; set; }

        // Navigation Properties
        [ForeignKey(nameof(EmployeeId))]
        public Employee? Employee { get; set; }

        [ForeignKey(nameof(ApprovedById))]
        public Employee? ApprovedByEmployee { get; set; }

        [Required]
        public DateTime FromDate { get; set; }

        [Required]
        public DateTime ToDate { get; set; }

        public decimal? ActualHours { get; set; }

        public int? HalfDay { get; set; }

        public int? FullDay { get; set; }

        [MaxLength(500)]
        public string? Purpose { get; set; }

        public string Status { get; set; } = "Pending";

        public DateTime? ApprovedOn { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public bool CanApprove { get; set; }

        public string? Remarks { get; set; }
    }

}

