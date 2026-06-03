namespace HRMS2.ViewModels
{
    public class OfferLetterVM
    {
        // dynamic candidate values (NOT stored in template)
        public string? CandidateName { get; set; }
        public string? FatherName { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? PinCode { get; set; }
        public string? FirstName { get; set; }

        // job info
        public string? Position { get; set; }
        public string? JoiningDate { get; set; }
        public string? Date { get; set; }

        // company
        public string? CompanyHeader { get; set; }
        public string? CompanyLogo { get; set; }

        // template fields (ONLY THESE SAVED)
        public string? Title { get; set; }
        public string? CandidateBlock { get; set; }
        public string? Content { get; set; }
        public string? DocumentList { get; set; }
        public string? FooterText { get; set; }
        public string? SignatureBlock { get; set; }
        public string SalaryTable { get; set; }

        // Salary Breakup
        public decimal? BasicMonthly { get; set; }
        public decimal? BasicAnnual { get; set; }

        public decimal? HRAMonthly { get; set; }
        public decimal? HRAAnnual { get; set; }

        public decimal? PPAMonthly { get; set; }
        public decimal? PPAAnnual { get; set; }

        public decimal? FunctionalMonthly { get; set; }
        public decimal? FunctionalAnnual { get; set; }

        public decimal? SpecialMonthly { get; set; }
        public decimal? SpecialAnnual { get; set; }

        public decimal? GrossMonthly { get; set; }
        public decimal? GrossAnnual { get; set; }

        public decimal? PFMonthly { get; set; }
        public decimal? PFAnnual { get; set; }

        public decimal? ESIMonthly { get; set; }
        public decimal? ESIAnnual { get; set; }

        public decimal? DeductionMonthly { get; set; }
        public decimal? DeductionAnnual { get; set; }

        public decimal? TakeHomeMonthly { get; set; }
        public decimal? TakeHomeAnnual { get; set; }
    }
}

//namespace HRMS2.ViewModels
//{
//    public class OfferLetterVM
//    {
//        public string? CandidateName { get; set; }
//        public string? Position { get; set; }
//        public string? Date { get; set; }
//        public string? Content { get; set; }

//        public string? CompanyHeader { get; set; }
//        public string? CompanyLogo { get; set; }

//        public string? Title { get; set; }
//        public string? CandidateBlock { get; set; }
//        public string? DocumentList { get; set; }
//        public string? FooterText { get; set; }
//        public string? SignatureBlock { get; set; }

//        public string? JoiningDate { get; set; }
//        //public string? CompanyHeader { get; set; }

//        //public string? Title { get; set; }

//        //public string? Date { get; set; }

//        //public string? CandidateName { get; set; }

//        //public string? CandidateBlock { get; set; }

//        //public string? Position { get; set; }

//        //public string? JoiningDate { get; set; }

//        //public string? Content { get; set; }

//        //public string? DocumentList { get; set; }

//        //public string? FooterText { get; set; }

//        // public string? SignatureBlock { get; set; }
//    }
//}
