using System;

namespace HRMS2.ViewModels
{
    public class ApprovalRequestVM
    {
        public int LeaveId { get; set; }

        public string EmployeeName { get; set; }

        public string RequestType { get; set; }

        public DateTime FromDate { get; set; }

        public DateTime ToDate { get; set; }

        public string Reason { get; set; }

        public string Status { get; set; }
    }
}