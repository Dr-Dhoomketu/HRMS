
    using System.ComponentModel.DataAnnotations;

    namespace HRMS2.Models
    {
        public class EmployeeFaceData
        {
            [Key]
            public int Id { get; set; }

            public int EmployeeId { get; set; }

            public string FaceData { get; set; }

            public DateTime CreatedDate { get; set; } = DateTime.Now;
        }
    }

