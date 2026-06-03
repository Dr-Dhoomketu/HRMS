using System;

namespace HRMS2.Models
{
    public class KRAListVM
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Designation { get; set; }

        public int PeriodId { get; set; }
        public string Quarter { get; set; }
        public string Remarks { get; set; }
        public string ApprovalStatus { get; set; }
        public int KRAId { get; set; }
        public bool CanEdit { get; set; }
        public bool CanApprove { get; set; }
       
        public bool IsKRAEnded { get; set; }
        public bool CanFillIDP { get; set; }
        public bool IsBehavioralAllowed { get; set; }
        public bool CanViewBehavioral { get; set; }
        public bool IsOwner { get; set; }
        public bool IsReportingManager { get; set; }
    }
}