namespace HRMS2.ViewModels
{
    public class FinalSettlementVM
    {
        public int EmployeeId { get; set; }

        public DateOnly? LetterDate { get; set; }

        public string? EmployeeName { get; set; }
        public string? EmployeeCode { get; set; }
        public string? EmployeeSignature { get; set; }
        public string? CompanyName { get; set; }

        public DateOnly? LastWorkingDay { get; set; }

        // For PDF footer
        public string? Witness1 { get; set; }
        public string? Witness2 { get; set; }
    }
}
