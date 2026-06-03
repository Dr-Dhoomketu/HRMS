using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
{
    public class CandidateInfo
    {
        public int Id { get; set; }

        [Required]
        public int CountryId { get; set; }
        public Country? Country { get; set; }


        public string Name { get; set; }

        public string Nationality { get; set; }


        public string? FilePath { get; set; }

         // Remarks
         public string Remarks { get; set; }

        // Employer
        public int CompanyId { get; set; }
        public CompanyMaster? Company { get; set; }


        // Fee
        public decimal FeeAmount { get; set; }

        public string PaidBy { get; set; } // Candidate / Employer

        public int FinalStatus { get; set; }  // 1 = Accept, 0 = Reject
        public string? VisaStage_Remark { get; set; }

    }
}
