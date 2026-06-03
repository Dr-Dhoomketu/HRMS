using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class SelfDevelopmentModel
    {
        [Key]
        public int Id { get; set; }

        public int KRAHeaderId { get; set; }

        public string KRATitle { get; set; }
        public string Measurement { get; set; }
        public string Timeline { get; set; }
        public int? Weightage { get; set; }
    }
}