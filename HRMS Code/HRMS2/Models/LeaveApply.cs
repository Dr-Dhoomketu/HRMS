using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class LeaveApply
    {
        [Key]
        public int id { get; set; }

        [Required]
        [Display(Name = "Employee ID")]
        public int EmployeeID { get; set; }

        [Display(Name = "Employee Name")]
        public string EmployeeName { get; set; }

        [Required]
        [Display(Name = "Department")]
        public int DepartmentID { get; set; }

        [Required]
        [Display(Name = "Leave Type")]
        public int LeaveTypeID { get; set; }

        [Required]
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        [Display(Name = "Duration (Days)")]
        public double Duration { get; set; }

        [Required]
        [Display(Name = "Day Type")]
        public string DayType { get; set; }

        [Display(Name = "Half Day Type")]
        public string? HalfDayType { get; set; }

        [Display(Name = "Reason for Leave")]
        public string Reason { get; set; }
        public string? Attachment { get; set; }

        // Used for uploading new file
        [ValidateNever]
        [NotMapped]
        public IFormFile AttachmentFile { get; set; } // used only for uploading

        //[NotMapped]
        //[Display(Name = "Attachment")]
        //public IFormFile? Attachment { get; set; }

        // ✅ Newly added to fix controller error
        [ValidateNever]
        [Display(Name = "Approver")]
        public string? Approver { get; set; }

        [ValidateNever]
        [Display(Name = "Approver Name")]
        public string? ApproverName { get; set; }

        [ValidateNever]
        [Display(Name = "Approver Role")]
        public string? ApproverRole { get; set; }

        [ValidateNever]
        [Display(Name = "Approval Status")]
        public string? ApprovalStatus { get; set; }

        [ValidateNever]
        [Display(Name = "Approval Date")]
        public DateTime? ApprovalDate { get; set; }

        [ValidateNever]
        [Display(Name = "Remarks")]
        public string? ApproverRemarks { get; set; }

        [NotMapped]
        public bool CanApprove { get; set; }
        [NotMapped]
        [ValidateNever]
        public string LeaveTypeName { get; set; }
        [NotMapped]
        public string? DepartmentName { get; set; }
        [NotMapped]
        [ValidateNever]
        public string LeaveTypeLookupCode { get; set; }   // Used only for display / logic

    }
    public class ApproveRequest
    {

        public int id { get; set; }
        public string status { get; set; }
        public string remarks { get; set; }
    }





}
