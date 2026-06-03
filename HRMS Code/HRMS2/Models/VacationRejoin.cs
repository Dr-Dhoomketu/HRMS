using System.ComponentModel.DataAnnotations;

using System.ComponentModel.DataAnnotations.Schema;
namespace HRMS2.Models
{
    public class VacationRejoin
    {
        public int Id { get; set; }
        public string EmpCode { get; set; }
        public string EmpName { get; set; }
        public int CompanyId { get; set; }
        public int LocationId { get; set; }
        public int CategoryId { get; set; }

        [Required]
        public DateTime RejoinDate { get; set; }
        public DateTime UpdatedDate { get; set; } = DateTime.Now;
    }

}
