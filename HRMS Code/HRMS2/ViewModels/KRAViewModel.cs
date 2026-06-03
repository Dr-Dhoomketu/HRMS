using System.Collections.Generic;

namespace HRMS2.Models
{
    public class KRAViewModel
    {
        public int EmployeeId { get; set; }
        public string Department { get; set; }
        public string Designation { get; set; }
        public string ReportingManager { get; set; }
        public int SelectedPeriodId { get; set; }

        public string Quarter { get; set; }

        public List<KRAEntry> KRAList { get; set; } = new List<KRAEntry>();

        public SelfDevelopmentModel SelfDevelopment { get; set; } = new SelfDevelopmentModel();

        
    }
}