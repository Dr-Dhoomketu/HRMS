using System;
using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class OfferVisaProcessingTracker
    {
        [Key]
        public int Id { get; set; }

        public string CandidateName { get; set; }

        public decimal? ApprovedSalary { get; set; }

        [DataType(DataType.Date)]
        public DateTime? OfferDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? OfferAcceptedDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? VisaStartDate { get; set; }

        public string MedicalStatus { get; set; }
        public string PCCStatus { get; set; }

        public string TicketIssued { get; set; }  // Yes / No

        [DataType(DataType.Date)]
        public DateTime? DeploymentDate { get; set; }

        public string BlockVisaNo { get; set; }
        public string MOFANo { get; set; }

        [DataType(DataType.Date)]
        public DateTime? VisaStampedDate { get; set; }

        public string IqamaIssued { get; set; }     // Yes / No
        public string GOSIRegistered { get; set; }  // Yes / No

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}
