//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Data.SqlClient;
//using Microsoft.Extensions.Configuration;
//using OfficeOpenXml;
//using OfficeOpenXml.Style;
//using System.Data;
//using System.Drawing;

//public class GOSIContributionReportController : Controller
//{
//    private readonly IConfiguration _configuration;

//    public GOSIContributionReportController(IConfiguration configuration)
//    {
//        _configuration = configuration;
//    }

//    // ======================================
//    // INDEX
//    // ======================================
//    public IActionResult Index(int? company, int? location, int? month, int? year)
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        using (SqlCommand cmd = new SqlCommand())
//        {
//            cmd.Connection = con;
//            cmd.CommandType = CommandType.Text;

//            cmd.CommandText = @"
//		SELECT
//            psd.EmployeeCode,
//			LTRIM(RTRIM(
//        CONCAT(e.FirstName, ' ',
//               NULLIF(e.MiddleName, ''), ' ',
//               e.LastName)
//    )) AS EmployeeName,
//            MAX(CASE WHEN psd.HeadName = 'Gross' THEN psd.Amount END) AS GrossSalary,

//            MAX(CASE 
//                WHEN psd.HeadName = 'Gosi'
//                 AND psd.HeadType = 'Employer_Statutory_Contributions'
//                THEN psd.Amount END) AS EmployerGOSI,

//            SUM(CASE 
//                WHEN psd.HeadType = 'Deduction'
//                THEN psd.Amount ELSE 0 END) AS TotalDeductions,

//            MAX(CASE 
//                WHEN psd.HeadName = 'NetPay'
//                THEN psd.Amount END) AS NetPay

//        FROM PayrollSalaryDetails psd
//		INNER JOIN Employees e
//    ON e.EmployeeCode = psd.EmployeeCode

//        WHERE psd.Month = @Month
//          AND psd.Year  = @Year
//        GROUP BY psd.EmployeeCode,
//		e.EmployeeCode,
//    e.FirstName,
//    e.MiddleName,
//    e.LastName
//        ORDER BY EmployeeName;";

//            cmd.Parameters.Add("@Month", SqlDbType.Int).Value = month ?? DateTime.Now.Month;
//            cmd.Parameters.Add("@Year", SqlDbType.Int).Value = year ?? DateTime.Now.Year;

//            cmd.Parameters.Add("@CompanyId", SqlDbType.Int)
//                .Value = company.HasValue ? company.Value : (object)DBNull.Value;

//            cmd.Parameters.Add("@LocationId", SqlDbType.Int)
//                .Value = location.HasValue ? location.Value : (object)DBNull.Value;


//            SqlDataAdapter da = new SqlDataAdapter(cmd);
//            da.Fill(dt);
//        }

//        ViewBag.Companies = GetCompanyList();
//        ViewBag.Locations = GetLocationList();
//        ViewBag.SelectedMonth = month ?? DateTime.Now.Month;
//        ViewBag.SelectedYear = year ?? DateTime.Now.Year;

//        return View(dt);
//    }




//    //    public IActionResult Index(int? company, int? location)
//    //    {
//    //        DataTable dt = new DataTable();

//    //        using (SqlConnection con = new SqlConnection(
//    //            _configuration.GetConnectionString("HRMSConnection")))
//    //        using (SqlCommand cmd = new SqlCommand())
//    //        {
//    //            cmd.Connection = con;
//    //            cmd.CommandType = CommandType.Text;

//    //            cmd.CommandText = @"
//    //            SELECT
//    //    psd.EmployeeCode,

//    //    MAX(CASE WHEN psd.HeadName = 'Gross' THEN psd.Amount END) AS GrossSalary,

//    //    MAX(CASE 
//    //        WHEN psd.HeadName = 'Gosi'
//    //         AND psd.HeadType = 'Employer_Statutory_Contributions'
//    //        THEN psd.Amount END) AS EmployerGOSI,

//    //    SUM(CASE 
//    //        WHEN psd.HeadType = 'Deduction'
//    //        THEN psd.Amount ELSE 0 END) AS TotalDeductions,

//    //    MAX(CASE 
//    //        WHEN psd.HeadName = 'NetPay'
//    //        THEN psd.Amount END) AS NetPay

//    //FROM PayrollSalaryDetails psd
//    //WHERE psd.Month = @Month
//    //  AND psd.Year  = @Year

//    //GROUP BY psd.EmployeeCode
//    //ORDER BY psd.EmployeeCode;";

//    //            cmd.Parameters.AddWithValue("@CompanyId",
//    //                company.HasValue ? company.Value : (object)DBNull.Value);

//    //            cmd.Parameters.AddWithValue("@LocationId",
//    //                location.HasValue ? location.Value : (object)DBNull.Value);

//    //            SqlDataAdapter da = new SqlDataAdapter(cmd);
//    //            da.Fill(dt);
//    //        }

//    //        ViewBag.Companies = GetCompanyList();
//    //        ViewBag.Locations = GetLocationList();

//    //        return View(dt);
//    //    }

//    // ======================================
//    // EXPORT TO EXCEL
//    // ======================================
//    public IActionResult ExportGOSIContributionReport(int? company, int? location)
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        using (SqlCommand cmd = new SqlCommand())
//        {
//            cmd.Connection = con;
//            cmd.CommandType = CommandType.Text;

//            cmd.CommandText = @"
//            SELECT
//                e.EmployeeCode AS EmployeeID,

//                LTRIM(RTRIM(
//                    CONCAT(e.FirstName,' ',e.MiddleName,' ',e.LastName)
//                )) AS EmployeeName,

//                e.GOSI AS GOSINumber,

//                e.BasicSalary,

//                CAST(e.BasicSalary * 0.10 AS DECIMAL(18,2)) AS EmployeeContribution,

//                CAST(e.BasicSalary * 0.12 AS DECIMAL(18,2)) AS EmployerContribution,

//                CAST(e.BasicSalary * 0.22 AS DECIMAL(18,2)) AS TotalContribution,

//                FORMAT(GETDATE(), 'MMM-yyyy') AS ContributionMonth

//            FROM Employees e
//            WHERE e.Active = 0
//              AND (@CompanyId IS NULL OR e.Ref_CompanyId = @CompanyId)
//              AND (@LocationId IS NULL OR e.Ref_LocationId = @LocationId)

//            ORDER BY EmployeeName";

//            cmd.Parameters.AddWithValue("@CompanyId",
//                company.HasValue ? company.Value : (object)DBNull.Value);

//            cmd.Parameters.AddWithValue("@LocationId",
//                location.HasValue ? location.Value : (object)DBNull.Value);

//            SqlDataAdapter da = new SqlDataAdapter(cmd);
//            da.Fill(dt);
//        }

//        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

//        using (var package = new ExcelPackage())
//        {
//            var ws = package.Workbook.Worksheets.Add("GOSI Contribution");

//            string[] headers =
//            {
//                "Employee ID",
//                "Employee Name",
//                "GOSI Number",
//                "Basic Salary",
//                "Employee Contribution",
//                "Employer Contribution",
//                "Total Contribution",
//                "Contribution Month"
//            };

//            for (int i = 0; i < headers.Length; i++)
//                ws.Cells[1, i + 1].Value = headers[i];

//            using (var range = ws.Cells[1, 1, 1, headers.Length])
//            {
//                range.Style.Font.Bold = true;
//                range.Style.Fill.PatternType = ExcelFillStyle.Solid;
//                range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
//                range.Style.Border.BorderAround(ExcelBorderStyle.Thin);
//            }

//            int row = 2;
//            foreach (DataRow dr in dt.Rows)
//            {
//                ws.Cells[row, 1].Value = dr["EmployeeID"];
//                ws.Cells[row, 2].Value = dr["EmployeeName"];
//                ws.Cells[row, 3].Value = dr["GOSINumber"];
//                ws.Cells[row, 4].Value = dr["BasicSalary"];
//                ws.Cells[row, 5].Value = dr["EmployeeContribution"];
//                ws.Cells[row, 6].Value = dr["EmployerContribution"];
//                ws.Cells[row, 7].Value = dr["TotalContribution"];
//                ws.Cells[row, 8].Value = dr["ContributionMonth"];

//                ws.Cells[row, 4, row, 7].Style.Numberformat.Format = "#,##0.00";

//                row++;
//            }

//            ws.Cells.AutoFitColumns();

//            return File(
//                package.GetAsByteArray(),
//                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
//                "GOSI_Contribution_Report.xlsx"
//            );
//        }
//    }

//    // ======================================
//    // DROPDOWNS
//    // ======================================
//    private DataTable GetCompanyList()
//    {
//        DataTable dt = new DataTable();
//        using (SqlDataAdapter da = new SqlDataAdapter(
//            "SELECT CompanyID, CompanyName FROM CompanyMasters",
//            _configuration.GetConnectionString("HRMSConnection")))
//        {
//            da.Fill(dt);
//        }
//        return dt;
//    }

//    private DataTable GetLocationList()
//    {
//        DataTable dt = new DataTable();
//        using (SqlDataAdapter da = new SqlDataAdapter(
//            "SELECT LocationID, LocationName FROM LocationMasters",
//            _configuration.GetConnectionString("HRMSConnection")))
//        {
//            da.Fill(dt);
//        }
//        return dt;
//    }
//}




using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using System.Linq;

public class GOSIContributionReportController : Controller
{
    private readonly HRMSDbContext _context;

    public GOSIContributionReportController(HRMSDbContext context)
    {
        _context = context;
    }

    // ======================================
    // INDEX
    // ======================================
    public IActionResult Index(int? company, int? location, int? month, int? year)
    {
        var data = GetGOSIContributionData(
            company,
            location,
            month ?? DateTime.Now.Month,
            year ?? DateTime.Now.Year
        );

        ViewBag.Companies = GetCompanyList();
        ViewBag.Locations = GetLocationList();
        ViewBag.SelectedMonth = month ?? DateTime.Now.Month;
        ViewBag.SelectedYear = year ?? DateTime.Now.Year;

        return View(data);
    }

    // ======================================
    // EXPORT TO EXCEL
    // ======================================
    public IActionResult ExportGOSIContributionReport(int? company, int? location, int? month, int? year)
    {
        var data = GetGOSIContributionData(
            company,
            location,
            month ?? DateTime.Now.Month,
            year ?? DateTime.Now.Year
        );

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("GOSI Contribution");

        string[] headers =
        {
            "Employee ID",
            "Employee Name",
            "Gross Salary",
            "Employer GOSI",
            "Total Deductions",
            "Net Pay"
        };

        for (int i = 0; i < headers.Length; i++)
            ws.Cells[1, i + 1].Value = headers[i];

        using (var range = ws.Cells[1, 1, 1, headers.Length])
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
            range.Style.Border.BorderAround(ExcelBorderStyle.Thin);
        }

        int row = 2;
        foreach (var x in data)
        {
            ws.Cells[row, 1].Value = x.EmployeeCode;
            ws.Cells[row, 2].Value = x.EmployeeName;
            ws.Cells[row, 3].Value = x.GrossSalary;
            ws.Cells[row, 4].Value = x.EmployerGOSI;
            ws.Cells[row, 5].Value = x.TotalDeductions;
            ws.Cells[row, 6].Value = x.NetPay;

            ws.Cells[row, 3, row, 6].Style.Numberformat.Format = "#,##0.00";
            row++;
        }

        ws.Cells.AutoFitColumns();

        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "GOSI_Contribution_Report.xlsx"
        );
    }

    // ======================================
    // CORE EF QUERY
    // ======================================
    private List<dynamic> GetGOSIContributionData(
    int? company,
    int? location,
    int month,
    int year)
    {
        var query =
            from psd in _context.PayrollSalaryDetails
            join e in _context.Employees
                on psd.EmployeeId equals e.Id
            join ed in _context.EmploymentDetails
                on e.Id equals ed.EmployeeId

            where psd.Month == month
               && psd.Year == year
               && (!company.HasValue || ed.CompanyId == company.Value)
               && (!location.HasValue || ed.LocationId == location.Value)

            group psd by new
            {
                e.EmployeeCode,
                e.FirstName,
                e.MiddleName,
                e.LastName
            }
            into g

            select new
            {
                EmployeeCode = g.Key.EmployeeCode,

                EmployeeName =
                    (g.Key.FirstName ?? "") + " " +
                    (g.Key.MiddleName ?? "") + " " +
                    (g.Key.LastName ?? ""),

                GrossSalary =
                    g.Where(x => x.HeadName == "Gross")
                     .Select(x => (decimal?)x.Amount)
                     .FirstOrDefault() ?? 0,

                EmployerGOSI =
                    g.Where(x =>
                            x.HeadName == "Gosi" &&
                            x.HeadType == "Employer_Statutory_Contributions")
                     .Select(x => (decimal?)x.Amount)
                     .FirstOrDefault() ?? 0,

                TotalDeductions =
                    g.Where(x => x.HeadType == "Deduction")
                     .Sum(x => (decimal?)x.Amount) ?? 0,

                NetPay =
                    g.Where(x => x.HeadName == "NetPay")
                     .Select(x => (decimal?)x.Amount)
                     .FirstOrDefault() ?? 0
            };

        return query
            .OrderBy(x => x.EmployeeName)
            .ToList<dynamic>();
    }
    private object GetCompanyList() =>
        _context.CompanyMasters
            .Select(x => new { x.CompanyId, x.CompanyName })
            .ToList();

    private object GetLocationList() =>
        _context.LocationMasters
            .Select(x => new { x.LocationId, x.LocationName })
            .ToList();
}
