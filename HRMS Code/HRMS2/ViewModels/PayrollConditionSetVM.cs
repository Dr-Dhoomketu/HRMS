namespace HRMS2.ViewModels
{
    public class PayrollConditionSetVM
    {
        public int Id { get; set; }
        public string CombineOperator { get; set; }
        public string ResultType { get; set; }
        public decimal? FixedValue { get; set; }
        public string? FormulaExpression { get; set; }
        public int Priority { get; set; } = 1;
        public List<PayrollConditionVM> Conditions { get; set; } = new();
    }
}