using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class Job
    {
        [Key]
        public int Id { get; set; }
        public string? JobCode { get; set; }

        [Display(Name ="Company")]
        public int? CompanyId { get; set; }
        public CompanyMaster? Company { get; set; }

        [Display(Name = "Location")]
        public int? LocationId { get; set; }
        public LocationMaster? Location { get; set; }
        
        [Display(Name = "Department")]
        public int? DepartmentId { get; set; }
        public DepartmentMaster? Department { get; set; }

        [Display(Name = "Designation")]
        public int? DesignationId { get; set; }
        public DesignationMaster? Designation { get; set; }

        [Display(Name = "Number of Vacancy")]
        public int NoOfVacancy { get; set; }

        [Display(Name = "Required By Date")] //has to be min 1 week from now
        public DateOnly? RequiredDate { get; set; } 

        [Required]
        public string? Experience { get; set; }

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal? CTC { get; set; }
        [NotMapped]
        public List<int>? SelectedSKills { get; set; }
        public ICollection<SkillJobBind>? SkillBind { get; set; }

        [Required]
        public string? Qualifications { get; set; }

        [Display(Name = "Job Description")]
        public string? JD { get; set; }

        public int RequesterId { get; set; }
        public Employee? Requester { get; set; }

        public int? ApproverId { get; set; } // HR or Admin
        public Employee? Approver { get; set; }

        public string Status { get; set; } = "Approval Pending"; //Approved, Approval Pending, Rejected, Closed

        public DateTime? CreatedDate { get; set; } = DateTime.Now;
        public DateTime? UpdatedDate { get; set; } = DateTime.Now;
    }
}
