using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{

    public class VacationRejoinHistory
    {
        public int Id { get; set; }
        public string EmpCode { get; set; }
        public string EmpName { get; set; }
        public DateTime? OldRejoinDate { get; set; }
        public DateTime NewRejoinDate { get; set; }
        public DateTime UpdatedDate { get; set; }
    }


}
