using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class TravelPolicyHeader
    {
        [Key]
        public int PolicyId { get; set; }

        public string PolicyName { get; set; }

        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }

        public DateTime EffectiveFrom { get; set; }
        public DateTime EffectiveTo { get; set; }

        public int? DesignationId { get; set; }

        public decimal? SalaryMinRange { get; set; }
        public decimal? SalaryMaxRange { get; set; }

        public ICollection<TravelPolicyDetail> Details { get; set; }
    }
}
