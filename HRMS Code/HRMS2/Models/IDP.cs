
    using System.ComponentModel.DataAnnotations;

    namespace HRMS2.Models
    {
        public class IDP
        {
            [Key]
            public int Id { get; set; }

            public int KRAHeaderId { get; set; }

            public string EmployeeStrength { get; set; }
            public string DevelopmentAreas { get; set; }
            public string LearningNeeds { get; set; }

            public int CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
        }
    }

