namespace HRMS2.ViewModels
{
    public class JobListVM
    {
        public string? JobCode { get; set; }
        public string? Company { get; set; }
        public string? Location { get; set; }
        public string? Department { get; set; }
        public string? Designation { get; set; }
        public int? NoOfVacancy { get; set; }
        public DateOnly? RequiredDate { get; set; }
    }
}
