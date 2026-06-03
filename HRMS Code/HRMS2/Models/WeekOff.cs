using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    [Table("WeekOff")]
    public class WeekOff
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        // Foreign keys
        [Display(Name = "Comapny")]
        public int CompanyId { get; set; }
        [Display(Name = "Location")]
        public int LocationId { get; set; }
        [Display(Name = "Grade")]
        public int? GradeId { get; set; }


        [Display(Name = "CategoryId")]
        public int CategoryId { get; set; }

        // Navigation properties
        [ForeignKey(nameof(CompanyId))]
        [ValidateNever]
        public CompanyMaster? Company { get; set; }

        [ForeignKey(nameof(CategoryId))]
        [ValidateNever]
        public CategoryMaster? Category { get; set; }

        [ForeignKey(nameof(LocationId))]
        [ValidateNever]
        public LocationMaster? Location { get; set; }

        [ForeignKey(nameof(GradeId))]
        [ValidateNever]
        public GradeMaster? Grade { get; set; }


        // Week off details
        public int WeeklyOffNumber { get; set; }

        public string? WeekOffDay1 { get; set; }
        public string? WeekOffDay2 { get; set; }
        [Required(ErrorMessage = "From Date is required")]
        [DataType(DataType.Date)]
        public DateTime Fromdate { get; set; }

        [Required(ErrorMessage = "To Date is required")]
        [DataType(DataType.Date)]
        public DateTime Todate { get; set; }

    }
}

