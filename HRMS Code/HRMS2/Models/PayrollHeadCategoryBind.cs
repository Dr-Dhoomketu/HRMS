namespace HRMS2.Models
{
    public class PayrollHeadCategoryBind
    {
        public int PayrollHeadId { get; set; }
        public PayrollHead? PayrollHead { get; set; }

        public int CategoryId { get; set; }
        public CategoryMaster? Category { get; set; }
    }
}
