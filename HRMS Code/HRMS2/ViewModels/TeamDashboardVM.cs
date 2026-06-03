using System;
using System.Collections.Generic;

namespace HRMS2.ViewModels
{
    public class TeamDashboardVM
    {
        public int TotalEmployees { get; set; }

        public int PresentToday { get; set; }

        public int AbsentToday { get; set; }

        public int LeaveToday { get; set; }

        public int WfhToday { get; set; }

        public int PendingApprovals { get; set; }

        public List<ApprovalRequestVM> ApprovalRequests { get; set; }
            = new List<ApprovalRequestVM>();

        public List<MonthlyLeaveTrendVM> MonthlyLeaveTrend { get; set; }
            = new List<MonthlyLeaveTrendVM>();

        public List<EmployeeAttendanceVM> EmployeeAttendance { get; set; }
            = new List<EmployeeAttendanceVM>();

        public LeaveDistributionVM LeaveDistribution { get; set; }
           = new LeaveDistributionVM();

        public List<WfhTrendVM> WfhTrend { get; set; }
            = new List<WfhTrendVM>();
    }
}