using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS2.Models
{
    public class VisaStageMasterVM
    {
        public VisaStageMaster VisaStage { get; set; }
        public List<VisaStageMaster> VisaStages { get; set; }
        public SelectList Countries { get; set; }
    }
}
