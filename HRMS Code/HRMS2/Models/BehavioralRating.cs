using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class BehavioralRating
    {
        [Key]
        public int Id { get; set; }

        public int KRAHeaderId { get; set; }  
        public int BehavioralTemplateId { get; set; }

        public int? SelfRating { get; set; }
        public string? SelfRemark { get; set; }

    
        public int? HODRating { get; set; }
        public string? HODRemark { get; set; }

        public int? adminRating { get; set; }
        public string? adminRemark { get; set; }

        public int CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}