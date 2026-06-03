using System;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class RecruitmentCostAnalysis
    {
        [Key]
        public int Id { get; set; }

        public string CandidateName { get; set; }

        public decimal? AgencyFee { get; set; }
        public decimal? VisaFee { get; set; }
        public decimal? MedicalCost { get; set; }
        public decimal? TicketCost { get; set; }
        public decimal? GovtCharges { get; set; }
        public decimal? TotalCost { get; set; }
        public string PaidBy { get; set; }

        public string CostCenter { get; set; }


        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}
