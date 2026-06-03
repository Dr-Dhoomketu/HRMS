namespace HRMS2.ViewModels
{
    public class ExperienceCertificateVM
    {
        public int EmployeeId { get; set; }

        // Auto filled
        public string? EmployeeName { get; set; }
        public string? EmployeeCode { get; set; }
        public string? PassportNumber { get; set; } = string.Empty;

        public DateOnly? FromDate { get; set; }
        public DateOnly? ToDate { get; set; }

        public string? CompanyName { get; set; }
        public string? Designation { get; set; }
        public string? Location { get; set; }

        // Certificate
        public DateOnly? CertificateDate { get; set; }

        // Signature
        public string? SignatoryName { get; set; }
        public string? SignatoryCompany { get; set; }
        public string? SignatoryLocation { get; set; }
    }

    public class ArabicExperienceCertificateVM
    {
        public int EmployeeId { get; set; }

        public DateOnly? CertificateDate { get; set; }

        public string? EmployeeNameEn { get; set; }
        public string? EmployeeNameAr { get; set; }

        public DateOnly? FromDate { get; set; }
        public DateOnly? ToDate { get; set; }
        public DateOnly? FromDateAr { get; set; }
        public DateOnly? ToDateAr { get; set; }

        public string? DesignationEn { get; set; }
        public string? DesignationAr { get; set; }

        public string? GeneralManagerEn { get; set; }
        public string? GeneralManagerAr { get; set; }
    }
}
