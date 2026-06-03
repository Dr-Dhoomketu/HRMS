namespace HRMS2.ViewModels
{
    public class PayrollConfigurationVM
    {
        public int Id { get; set; }
        public int PayrollHeadId { get; set; }
        public List<PayrollConditionSetVM> ConditionSets { get; set; } = new();
    }
}
