
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HRMS2.Models
    {
        public class TravelReimbursement
        {
            [Key]
            public int Id { get; set; }


            public int EmployeeId { get; set; }

        public int? DesignationId { get; set; }   

        public int CityCategoryId { get; set; }

            public DateTime FromDate { get; set; }

            public DateTime ToDate { get; set; }

          
            [Column(TypeName = "decimal(18,2)")]
            public decimal? BreakfastTotalAmount { get; set; }

            [Column(TypeName = "decimal(18,2)")]
            public decimal? LunchTotalAmount { get; set; }

            [Column(TypeName = "decimal(18,2)")]
            public decimal? DinnerTotalAmount { get; set; }

        
            [Column(TypeName = "decimal(18,2)")]
            public decimal? Lodging { get; set; }

   
            [Column(TypeName = "decimal(18,2)")]
            public decimal? TravelTotalAmount { get; set; }

         
            public DateTime ApplyDate { get; set; }

            [Column(TypeName = "decimal(18,2)")]
            public decimal? AdvancePaid { get; set; }

            [Column(TypeName = "decimal(18,2)")]
            public decimal? BalanceAmount { get; set; }

            [Column(TypeName = "decimal(18,2)")]
            public decimal? Total { get; set; }
        public string? VehicleType { get; set; }
        public string? TravelType { get; set; }

        public decimal? TravelKM { get; set; }   

        [Column(TypeName = "decimal(18,2)")]
        public decimal? TravelTotalAmountLocal { get; set; }
        public string? FileUpload { get; set; }

        public string? Remarks { get; set; }

        [ValidateNever]
        [ForeignKey("EmployeeId")]
        public Employee Employee { get; set; }

        [ValidateNever]
        [ForeignKey("DesignationId")]
        public DesignationMaster Designation { get; set; }

        [NotMapped]
        public IFormFile? UploadFile { get; set; }

        public string ApprovalStatus { get; set; } = "Pending";

        [NotMapped]
        public bool CanApprove { get; set; }

    }
    }

