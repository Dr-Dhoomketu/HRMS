
using Microsoft.AspNetCore.Mvc.Rendering;
namespace HRMS2.ViewModels
{
    public class PayrollCalculationViewModel_Agro
    {
        public int Ref_CompanyId { get; set; }
        public int Ref_LocationId { get; set; }
        public string? EmployeeCategory { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        public List<SelectListItem> Companies { get; set; } = new();
        public List<SelectListItem> Locations { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();

        public List<PayrollEmployeeRow_Agro> Employees { get; set; } = new();
        public List<PayrollEmployeeSalaryRow_Agro> SalaryRows { get; set; } = new();

    }

    public class PayrollEmployeeRow_Agro
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; } = "";
        public string Designation { get; set; }

        public decimal PresentDays { get; set; }
        public decimal AbsentDays { get; set; }
        public decimal Holidays { get; set; }
        public decimal WeekOffs { get; set; }
        public decimal LeaveDays { get; set; }

        public decimal ODFullDays { get; set; }
        public decimal ODHalfDays { get; set; }
        public decimal HalfDays { get; set; }
        public decimal TotalPayDays { get; set; }
        public int SandwichAbsentDays { get; set; }
        public string? SandwichRemark { get; set; }
    }
    public class PayrollEmployeeSalaryRow_Agro
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }

        public Dictionary<string, decimal> Earnings { get; set; }
            = new Dictionary<string, decimal>();

        public Dictionary<string, decimal> Deductions { get; set; }
            = new Dictionary<string, decimal>();


        public Dictionary<string, decimal> EmployerContributions { get; set; }
            = new Dictionary<string, decimal>();

        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
    }


}
