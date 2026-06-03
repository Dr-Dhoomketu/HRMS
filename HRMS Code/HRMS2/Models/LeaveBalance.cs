using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Models
{
    public class LeaveBalance
    {
        [Key]
        public int id {  get; set; }
        public string Empcode { get; set; }
        public string Name { get; set; }


        [Precision(18, 2)]
        public decimal Casual{  get; set; }

        [Precision(18, 2)]
        public decimal Sick { get; set; }

        [Precision(18, 2)]
        public decimal Earn { get; set; }

    }
}
