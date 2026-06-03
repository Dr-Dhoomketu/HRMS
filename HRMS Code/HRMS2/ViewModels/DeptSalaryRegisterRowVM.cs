namespace HRMS2.ViewModels
{
    public class DeptSalaryRegisterRowVM
    {
        public string Department { get; set; }
        public string EmpCode { get; set; }
        public string EmpName { get; set; }
        public string Designation { get; set; }

        public decimal EntitledSalary { get; set; }
        public decimal PayableDays { get; set; }

        // 🔥 Dynamic heads
        public Dictionary<string, decimal> Earnings { get; set; } = new();
        public Dictionary<string, decimal> Deductions { get; set; } = new();

        public decimal TotalEarning { get; set; }
        public decimal TotalDeduction { get; set; }
        public decimal NetPay { get; set; }
    }
    //public class DeptSalaryRegisterRowVM
    //{
    //    public string Department { get; set; }
    //    public string EmpCode { get; set; }
    //    public string EmpName { get; set; }
    //    public string Designation { get; set; }

    //    public decimal EntitledSalary { get; set; }
    //    public decimal PayableDays { get; set; }

    //    // Earnings
    //    public decimal EarnedBasic { get; set; }
    //    public decimal EarnedHRA { get; set; }
    //    public decimal EarnedConveyance { get; set; }
    //    public decimal EarnedMedical { get; set; }
    //    public decimal TotalEarning { get; set; }

    //    // Deductions (fixed + variable)
    //    public decimal SecurityDeposit { get; set; }
    //    public decimal OtherDeduction { get; set; }
    //    public decimal Mediclaim { get; set; }
    //    public decimal WelfareDeduction { get; set; }
    //    public decimal PFEmployee { get; set; }
    //    public decimal ESIEmployee { get; set; }
    //    public decimal Advance { get; set; }
    //    public decimal TDS { get; set; }

    //    public decimal TotalDeduction { get; set; }
    //    public decimal NetPay { get; set; }
    //}


}
