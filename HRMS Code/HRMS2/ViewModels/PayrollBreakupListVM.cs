using HRMS2.Models;

namespace HRMS2.ViewModels
{
    public class PayrollBreakupListVM
    {
        public Dictionary<int, CategorySummary> Categories { get; set; }
    }
    public class CategorySummary
    {
        public string CategoryName { get; set; }
        public List<EmployeeBreakupRow> Employees { get; set; }
        public List<PayrollHeadInfo>? HeadNames { get; set; }
    }

    public class EmployeeBreakupRow
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public Dictionary<string, decimal> HeadValues { get; set; } // Key: HeadName, Value: Amount
    }

    public class PayrollHeadInfo
    {
        public string HeadName { get; set; }
        public string FormulaHeadName { get; set; }
    }
}
