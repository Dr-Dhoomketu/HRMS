
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    namespace HRMS2.Models
    {
        public class ProjectAssign
        {
            [Key]
            public int Id { get; set; }

            [Required]
            public string? EmployeeCode { get; set; }

            [Required]
            [ForeignKey(nameof(Company))]
            public int? Ref_CompanyId { get; set; }

            [Required]
            [ForeignKey(nameof(Location))]
            public int? Ref_LocationId { get; set; }

            [Required]
            [ForeignKey(nameof(Project))]
            public int? ProjectId { get; set; }

            [Required]
            [DataType(DataType.Date)]
            public DateTime FromDate { get; set; }

            [DataType(DataType.Date)]
            public DateTime? ToDate { get; set; }

            public bool IsActive { get; set; } = true;

            [StringLength(100)]
            public string? CreatedBy { get; set; }

            public DateTime CreatedDate { get; set; } = DateTime.Now;

            [StringLength(100)]
            public string? ModifiedBy { get; set; }

            public DateTime? ModifiedDate { get; set; }

            // ---------- Navigation Properties ----------
            public virtual CompanyMaster? Company { get; set; }

            public virtual LocationMaster? Location { get; set; }

            public virtual ProjectMaster? Project { get; set; }

            public virtual Employee? Employee { get; set; }
        }
    }


