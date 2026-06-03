using HRMS2.Models;

namespace HRMS2.ViewModels
{
    public class HRDashboardVM
    {
        public int TotalEmployees { get; set; }
        public int NewJoinees { get; set; }
        public int LateArrivals { get; set; }
        public decimal TotalPayroll { get; set; }

        public int TodayPresent { get; set; }
        public int TodayLate { get; set; }
        public int TodayAbsent { get; set; }
        public int Holiday { get; set; }
        public int WeekOff { get; set; }

        public int TotalP { get; set; }
        public int TotalA { get; set; }
        public int TotalWO { get; set; }
        public int TotalH { get; set; }

        public int ActiveEmployees { get; set; }

        public int InActiveEmployees { get; set; }

        public List<LeaveApply> PendingApprovals { get; set; }
        public List<Employee> UpcomingBirthdays { get; set; }
        // public List<EmployeeTypeSummaryVM> EmployeeTypeSummary { get; set; }
        public List<EmployeeTypeSummaryVM> EmployeeTypeSummary { get; set; }
         = new List<EmployeeTypeSummaryVM>();

        public List<LeaveSummaryVM> LeaveTypeSummary { get; set; }
    = new List<LeaveSummaryVM>();

        public List<AttendanceFilterVM> WeeklyAttendance { get; set; }
    = new List<AttendanceFilterVM>();


        // ================= Late Arrival =================
        public List<TodayAttendanceVM> TodayAttendanceList { get; set; } = new();


        // ================= Recruitment =================
        public int TotalApplicants { get; set; }
        public int TotalHired { get; set; }
        public int AvgHiringDays { get; set; }

        public int TotalApplications { get; set; }
        public int TotalScreening { get; set; }
        public int TotalInterview { get; set; }
        public int TotalHiredRecruitment { get; set; }

        public decimal ApplicationsPercent { get; set; }
        public decimal ScreeningPercent { get; set; }
        public decimal InterviewPercent { get; set; }
        public decimal HiredPercent { get; set; }

        public int SaudiEmployees { get; set; }
        public int NonSaudiEmployees { get; set; }

        public int PermanentEmployees { get; set; }
        public int ContractEmployees { get; set; }


        // ================= Recruitment =================


        // Recruitment Plan Summary
        public int TotalRecruitmentPlans { get; set; }
        public int TotalVacancies { get; set; }
        public int TotalVacancyFulfilled { get; set; }
        public int TotalVacancyBalance { get; set; }

        // Interview Summary
        public int TotalRecommended { get; set; }
        public int TotalRejected { get; set; }

        // Resume Bank Summary
        public int ExperiencedCandidates { get; set; }
        public int FreshersCandidates { get; set; }

        // Round Statistics
        public int TotalTechnicalRounds { get; set; }
        public int TotalHRRounds { get; set; }
    }
}