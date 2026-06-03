namespace HRMS2.ViewModels
{
    public class BehavioralVM
    {
        public int TemplateId { get; set; }
        public int SrNo { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }

        public int? SelfRating { get; set; }
        public string SelfRemark { get; set; }

        public int? HODRating { get; set; }
        public string HODRemark { get; set; }

        public int? adminRating { get; set; }
        public string adminRemark { get; set; }
    }
}
