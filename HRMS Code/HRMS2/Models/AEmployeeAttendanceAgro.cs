namespace HRMS2.Models
{
    public class AEmployeeAttendanceAgro
    {
        public string? empname { get; set; }
        public string paycode { get; set; }
        public DateTime dateoffice { get; set; }
        public DateTime? in1 { get; set; }
        public DateTime? out2 { get; set; }
        public string? departmentcode { get; set; }
        public string? designation { get; set; }
        public DateTime? shiftstarttime { get; set; }
        public DateTime? shiftendtime { get; set; }
        public decimal? leavevalue { get; set; }
        public decimal? presentvalue { get; set; }
        public decimal? absentvalue { get; set; }
        public decimal? holiday_value { get; set; }
        public string? status { get; set; }
        public string? shift { get; set; }
        
    }
}
