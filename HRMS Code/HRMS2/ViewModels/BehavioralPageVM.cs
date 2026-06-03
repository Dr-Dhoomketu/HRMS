namespace HRMS2.ViewModels
{
    public class BehavioralPageVM
    {
        public int EmpId { get; set; }
        public int PeriodId { get; set; }

        public bool IsEmployee { get; set; }
        public bool IsReportingHOD { get; set; }
        public bool IsAdmin { get; set; }

        public List<BehavioralVM> Data { get; set; }
    }
}
