using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
namespace HRMS2.Models
{
    public class VacationSettlementModel
    {
        public int Id { get; set; }

        public string EmpCode { get; set; }
        [ValidateNever]
        public string EmployeeName { get; set; }

        public int? CompanyId { get; set; }
        public int? LocationId { get; set; }
        public int? CategoryId { get; set; }

        public bool IsLeaveCycleStart { get; set; }

        public string? VacationType { get; set; }

        public DateTime? ActualDueDate { get; set; }
        public string? Period { get; set; }
        [Precision(18, 2)]
        public decimal? LeaveSalaryAmount { get; set; }
        public string? LeaveSalary { get; set; }
        [Precision(18, 2)]
        public decimal? Leavedays { get; set; }
        [Precision(18, 2)]
        public decimal? TicketCharges { get; set; }
        [Precision(18, 2)]
        public decimal? Total { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Remarks { get; set; }

        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }

        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }

        [NotMapped]
        public bool CanApprove { get; set; }
        public string? ApprovalStatus { get; set; }
        public int CurrentApprovalLevel { get; set; } = 1;
        public int FinalApprovalLevel { get; set; }


    }
}