namespace HRMS2.Models
{
    public class LetterTemplate
    {
        public int Id { get; set; }
        public string TemplateType { get; set; }

        public string Title { get; set; }
        public string Content { get; set; }
        public string DocumentList { get; set; }
        public string FooterText { get; set; }
        public string SignatureBlock { get; set; }
        public string CandidateBlock { get; set; }
    }
}
