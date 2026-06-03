using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class LocationMaster
    {
        [Key]
        public int LocationId { get; set; }

        public int? Ref_CorporateId { get; set; }
        [ForeignKey(nameof(Ref_CorporateId))]
        public CorporateMaster? Corporate { get; set; }

        public int? Ref_CompanyId { get; set; }
        [ForeignKey(nameof(Ref_CompanyId))]
        public CompanyMaster? Company { get; set; }

        [StringLength(50)]
        public string? LocationCode { get; set; }

        [StringLength(150)]
        public string? LocationName { get; set; }

        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [StringLength(200)]
        public string? AddressLine1 { get; set; }

        [StringLength(200)]
        public string? AddressLine2 { get; set; }

        //  Navigation properties 
        [ForeignKey("CityMaster")]
        public int? CityId { get; set; }
        public City? City { get; set; }

        [ForeignKey("StateMaster")]
        public int? StateId { get; set; }
        public State? State { get; set; }

        [ForeignKey("CountryMaster")]
        public int? CountryId { get; set; }
        public Country? Country { get; set; }

        [StringLength(10)]
        public string? PostalCode { get; set; }

        [StringLength(20)]
        public string? GSTIN { get; set; }

        [StringLength(20)]
        public string? PAN { get; set; }

        [StringLength(100)]
        public string? LocationType { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        [Display(Name = "Global")]
        public bool IsGlobal { get; set; }

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public int? CreatedBy { get; set; }

        public int? ModifiedBy { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public ICollection<LeaveMaster>? LeaveMasters { get; set; }
    }

}
