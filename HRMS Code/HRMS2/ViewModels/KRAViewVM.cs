using HRMS2.ViewModels;
using System;
using System.Collections.Generic;

namespace HRMS2.Models
{
    public class KRAViewPageVM
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public string Designation { get; set; }
        public string ReportingManager { get; set; }

        public string Quarter { get; set; }
        public string ApprovalStatus { get; set; }

        public List<KRAEntry> KRAList { get; set; }
        public SelfDevelopmentModel SelfDevelopment { get; set; }

        public List<BehavioralVM> BehavioralList { get; set; }
        public IDP IDP { get; set; }
    }
}