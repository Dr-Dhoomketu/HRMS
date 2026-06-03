namespace HRMS2.ViewModels
{
    public class WarningLetterVM
    {
        public int EmployeeId { get; set; }

        public DateOnly? LetterDate { get; set; }

        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string CompanyName { get; set; }

        public DateOnly? IncidentDate { get; set; }
        public string IncidentLocation { get; set; }
        public string IncidentDescription { get; set; }

        public DateOnly? AcknowledgeBy { get; set; }

        public string ManagerName { get; set; }
        public string ManagerDesignation { get; set; }
        public string Witness1Name { get; set; }
        public string Witness1Designation { get; set; }
        public string Witness2Name { get; set; }
        public string Witness2Designation { get; set; }
        public string Witness3Name { get; set; }
        public string Witness3Designation { get; set; }
    }
}
