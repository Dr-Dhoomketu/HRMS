namespace HRMS2.ViewModels
{
    public class DeptSummaryRegisterVM
    {
        public int SNo { get; set; }
        public string Department { get; set; }
        public int PaymentMonth { get; set; }
        public int PaymentYear { get; set; }
        public int EmployeeCount { get; set; }

        public Dictionary<string, decimal> Earnings { get; set; } = new();
        public Dictionary<string, decimal> Deductions { get; set; } = new();

        public decimal TotalEarning { get; set; }
        public decimal TotalDeduction { get; set; }
        public decimal NetPay { get; set; }
    }


}
