using System.ComponentModel.DataAnnotations;

namespace HRMS2.Models
{
    public class Deputation
    {
        public int Id { get; set; }

        public string? EmployeeCode { get; set; }
        public string? ParentCompany { get; set; }
        public string? ParentLocation { get; set; }

        [DataType(DataType.Date)]
        public DateTime FromDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ToDate { get; set; }

        public string? CompanyA { get; set; }
        //public string? LocationA { get; set; }
        public string? ProjectA { get; set; }
        public string? SupervisorA { get; set; }
        public string? CostCenterA { get; set; }

        public string? CompanyB { get; set; }
       // public string? LocationB { get; set; }
        public string? ProjectB { get; set; }
        public string? SupervisorB { get; set; }
        public string? CostCenterB { get; set; }

        public bool OnDeputation { get; set; }
    }
}
