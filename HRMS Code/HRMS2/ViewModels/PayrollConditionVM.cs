namespace HRMS2.ViewModels
{
    public class PayrollConditionVM
    {
        public int Id { get; set; }
        public string CriteriaScope { get; set; }
        public string Field { get; set; }
        public string ConditionType { get; set; }
        public string? FromValue { get; set; }
        public string? ToValue { get; set; }
    }
}
