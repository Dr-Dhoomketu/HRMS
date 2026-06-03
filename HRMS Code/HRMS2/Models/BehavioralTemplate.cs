
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

    namespace HRMS2.Models
    {
        public class BehavioralTemplate
        {
            [Key]
            public int Id { get; set; }   

            public int SrNo { get; set; }

            [Required]
            [StringLength(200)]
            public string Title { get; set; }

            [Required]
            [StringLength(1000)]
            public string Description { get; set; }

            [Required]
            [StringLength(20)]
            public string Quarter { get; set; }

            public int CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }

            public int? ModifiedBy { get; set; }
            public DateTime? ModifiedDate { get; set; }

        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }

        [ValidateNever]
        [ForeignKey("Ref_CompanyId")]
        public CompanyMaster Company { get; set; }

        [ValidateNever]
        [ForeignKey("Ref_LocationId")]
        public LocationMaster Location { get; set; }
    }
    }

