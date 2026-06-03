using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class OnboardingStageMaster
    {
        [Key]
        public int StageId { get; set; }

        public int? CountryId { get; set; }

        public int? CompanyId { get; set; }

        [Required]
        public string StageName { get; set; }

        public int StageSequence { get; set; }

        [ForeignKey("CountryId")]
        public Country Country { get; set; }
    }
}