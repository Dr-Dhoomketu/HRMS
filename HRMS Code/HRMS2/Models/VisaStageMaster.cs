using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class VisaStageMaster
    {
        [Key]
        public int StageId { get; set; }

      
        public int CountryId { get; set; }
        public Country? Country { get; set; }

        [Required(ErrorMessage = "Stage Name is required")]
        public string StageName { get; set; }

        public int StageSequence { get; set; }       

        public bool IsActive { get; set; } = true;
        public int? CompanyId { get; set; }
    }
}
