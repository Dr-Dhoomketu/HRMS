using OfficeOpenXml.Attributes;

namespace HRMS2.Models.DTO
{
    public class ApproveDTO
    {
        public int Id { get; set; }
        public int ApproverId { get; set; }
        public int ApproverLevel { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
    }

    public class OvertimeEmployeeDTO
    {
        public int EmployeeId { get; set; }
        public string? EmployeeCode { get; set; }
        public string? EmployeeName { get; set; }
        public TimeOnly? ActualWorkedHours { get; set; }
        public int OverTimeId { get; set; }
        public string? Purpose { get; set; }
    }
    public class BulkOvertimeRequest
    {
        public int DepartmentId { get; set; }
        public int ShiftId { get; set; }
        public DateOnly OverTimeDate { get; set; }
        public string Purpose { get; set; }
        public List<EmployeeOvertimeDto> Employees { get; set; }
    }

    public class EmployeeOvertimeDto
    {
        public int EmployeeId { get; set; }
        public int OverTimeHours { get; set; }
    }
    public class MultiApproveDto
    {
        public int Id { get; set; }
        public int ApproverId { get; set; }
        public int ApproverLevel { get; set; }
    }
    public class OvertimeReportVM
    {
        [EpplusTableColumn(Header = "Employee Code")]
        public string EmployeeCode { get; set; }
        [EpplusTableColumn(Header = "Employee Name")]
        public string EmployeeName { get; set; }
        public string Company { get; set; }
        public string Location { get; set; }
        public string Department { get; set; }
        public string Designation { get; set; }
        public string Date { get; set; }
        public string Shift { get; set; }
        [EpplusTableColumn(Header = "Shift Hours")]
        public string ShiftHours { get; set; }
        [EpplusTableColumn(Header = "Working Hours")]
        public string WorkingHours { get; set; }
        [EpplusTableColumn(Header = "Overtime Hours")]
        public string OvertimeHours { get; set; }
        [EpplusTableColumn(Header = "Applied Overtime Hours")]
        public string AppliedOvertimeHours { get; set; }
        [EpplusTableColumn(Header = "Overtime Rate")]
        public int OTRate { get; set; }
        [EpplusTableColumn(Header = "Overtime Amount")]
        public int OTAmount { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
    }
}
