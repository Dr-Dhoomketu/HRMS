using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class KRAEntry
    {
        [Key]
        public int Id { get; set; }

        public int KRAHeaderId { get; set; }

        public string KRATitle { get; set; }
        public string KRADescription { get; set; }
        public string Measurement { get; set; }
        public string Timeline { get; set; }
        public int? Weightage { get; set; }

    }
}