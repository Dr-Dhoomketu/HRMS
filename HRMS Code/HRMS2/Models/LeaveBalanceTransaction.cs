using System.ComponentModel.DataAnnotations;
namespace HRMS2.Models
{
    public class LeaveBalanceTransaction
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        public int LeaveDetailId { get; set; }

        [Required]
        public decimal PreviousBalance { get; set; }

        [Required]
        public decimal CreditAmount { get; set; }

        [Required]
        public decimal DeditAmount { get; set; }


        [Required]
        public decimal NewBalance { get; set; }

        [Required]
        public DateTime CreditDate { get; set; }

        [Required]
        [StringLength(50)]
        public string CreditType { get; set; }

        [StringLength(200)]
        public string Remarks { get; set; }
    }
}
