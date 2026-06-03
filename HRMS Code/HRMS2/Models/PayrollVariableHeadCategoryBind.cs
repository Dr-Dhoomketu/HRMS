namespace HRMS2.Models
{
    public class PayrollVariableHeadCategoryBind
    {
        public int Id { get; set; }
        public PayrollVariableHead? PayrollVariableHead { get; set; }

        public int CategoryId { get; set; }
        public CategoryMaster? Category { get; set; }
    }
}
