using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.ViewModels
{
    public class GuaranteeLetterVM
    {
        public int EmployeeId { get; set; }

        // Auto-filled + Editable
        public string? EmployeeName { get; set; }
        public string? EmployeeCode { get; set; }
        public string? CompanyName { get; set; }
        public string? Designation { get; set; }
        public DateOnly? DateOfIssue { get; set; }

        // Manual
        public int? GuarantorId { get; set; }
        public string? GuarantorName { get; set; }
        public string? ManagingDirector { get; set; }
        public string? SignatureName { get; set; }
        public string? AcknowledgmentName { get; set; }
        public DateOnly? AcknowledgementDate { get; set; }
    }
}
