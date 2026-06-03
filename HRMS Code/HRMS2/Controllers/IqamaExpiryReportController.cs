



//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Data.SqlClient;
//using Microsoft.Extensions.Configuration;
//using OfficeOpenXml;
//using OfficeOpenXml.Style;
//using System.Data;
//using System.Drawing;

//public class IqamaExpiryReportController : Controller
//{
//    private readonly IConfiguration _configuration;

//    public IqamaExpiryReportController(IConfiguration configuration)
//    {
//        _configuration = configuration;
//    }

//    // ======================================
//    // INDEX
//    // ======================================
//    public IActionResult Index(int? company, int? location)
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        using (SqlCommand cmd = new SqlCommand())
//        {
//            cmd.Connection = con;
//            cmd.CommandType = CommandType.Text;

//            cmd.CommandText = @"
//          SELECT
//    e.EmployeeCode AS EmployeeID,

//    LTRIM(RTRIM(
//        CONCAT(e.FirstName, ' ', e.MiddleName, ' ', e.LastName)
//    )) AS EmployeeName,

//    e.Nationality,
//    edoc.DocumentValue,
//    edoc.ExpiryDate,

//    DATEDIFF(
//        DAY,
//        CAST(GETDATE() AS DATE),
//        edoc.ExpiryDate
//    ) AS DaysRemaining,

//    CASE
//        WHEN edoc.ExpiryDate < CAST(GETDATE() AS DATE)
//            THEN 'Expired'
//        WHEN DATEDIFF(
//                DAY,
//                CAST(GETDATE() AS DATE),
//                edoc.ExpiryDate
//             ) BETWEEN 0 AND 30
//            THEN 'Expiring Soon'
//        ELSE 'Valid'
//    END AS Status

//FROM Employees e
//INNER JOIN EmploymentDetails ed
//    ON e.Id = ed.EmployeeId
//INNER JOIN EmployeeDocuments edoc
//    ON edoc.EmployeeId = e.Id

//WHERE
//    ed.ResignationDate IS NULL              
//    AND edoc.ExpiryDate IS NOT NULL
//    AND (@CompanyId IS NULL OR ed.CompanyId = @CompanyId)
//    AND (@LocationId IS NULL OR ed.LocationId = @LocationId)

//ORDER BY edoc.ExpiryDate;";

//            cmd.Parameters.AddWithValue("@CompanyId",
//                company.HasValue ? company.Value : (object)DBNull.Value);

//            cmd.Parameters.AddWithValue("@LocationId",
//                location.HasValue ? location.Value : (object)DBNull.Value);

//            SqlDataAdapter da = new SqlDataAdapter(cmd);
//            da.Fill(dt);
//        }

//        ViewBag.Companies = GetCompanyList();
//        ViewBag.Locations = GetLocationList();

//        return View(dt);
//    }

//    // ======================================
//    // EXPORT TO EXCEL
//    // ======================================
//    public IActionResult ExportIqamaExpiryReport(int? company, int? location)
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

//                e.Nationality,
//                e.IqamaNumber,
//                e.IqamaExpiryDate,

//                DATEDIFF(DAY, GETDATE(), e.IqamaExpiryDate) AS DaysRemaining,

//                CASE
//                    WHEN e.IqamaExpiryDate < CAST(GETDATE() AS DATE)
//                        THEN 'Expired'
//                    WHEN DATEDIFF(DAY, GETDATE(), e.IqamaExpiryDate) BETWEEN 0 AND 30
//                        THEN 'Expiring Soon'
//                    ELSE 'Valid'
//                END AS Status

//            FROM Employees e
//            WHERE e.Active = 0
//              AND e.IqamaExpiryDate IS NOT NULL
//              AND (@CompanyId IS NULL OR e.Ref_CompanyId = @CompanyId)
//              AND (@LocationId IS NULL OR e.Ref_LocationId = @LocationId)

//            ORDER BY e.IqamaExpiryDate";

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
//            var ws = package.Workbook.Worksheets.Add("Iqama Expiry Report");

//            string[] headers =
//            {
//                "Employee ID",
//                "Employee Name",
//                "Nationality",
//                "Iqama Number",
//                "Iqama Expiry Date",
//                "Days Remaining",
//                "Status"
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
//                ws.Cells[row, 3].Value = dr["Nationality"];
//                ws.Cells[row, 4].Value = dr["IqamaNumber"];
//                ws.Cells[row, 5].Value = dr["IqamaExpiryDate"];
//                ws.Cells[row, 6].Value = dr["DaysRemaining"];
//                ws.Cells[row, 7].Value = dr["Status"];

//                ws.Cells[row, 5].Style.Numberformat.Format = "dd-MMM-yyyy";

//                ws.Cells[row, 7].Style.Font.Color.SetColor(
//                    dr["Status"].ToString() == "Expired" ? Color.Red :
//                    dr["Status"].ToString() == "Expiring Soon" ? Color.Orange :
//                    Color.Green
//                );

//                row++;
//            }

//            ws.Cells.AutoFitColumns();

//            return File(
//                package.GetAsByteArray(),
//                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
//                "Iqama_Expiry_Report.xlsx"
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



using Microsoft.AspNetCore.Mvc;
using HRMS2.Data;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Drawing;
using System.Linq;

public class IqamaExpiryReportController : Controller
{
    private readonly HRMSDbContext _context;

    public IqamaExpiryReportController(HRMSDbContext context)
    {
        _context = context;
    }

    // ======================================
    // INDEX
    // ======================================
    public IActionResult Index(int? company, int? location)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        var query =
            from e in _context.Employees
            join ed in _context.EmploymentDetails
                on e.Id equals ed.EmployeeId
            join doc in _context.EmployeeDocuments
                on e.Id equals doc.EmployeeId

            where ed.ResignationDate == null
               && doc.ExpiryDate != null
               && (!company.HasValue || ed.CompanyId == company.Value)
               && (!location.HasValue || ed.LocationId == location.Value)

            let expiryDate = doc.ExpiryDate.Value

            select new
            {
                EmployeeID = e.EmployeeCode,

                EmployeeName =
                    (e.FirstName ?? "") + " " +
                    (e.MiddleName ?? "") + " " +
                    (e.LastName ?? ""),

                e.Nationality,

                IqamaNumber = doc.DocumentValue,
                IqamaExpiryDate = expiryDate,

                // ✅ SAFE DateOnly calculation
                DaysRemaining = expiryDate.DayNumber - today.DayNumber,

                Status =
                    expiryDate < today
                        ? "Expired"
                        : expiryDate.DayNumber - today.DayNumber <= 30
                            ? "Expiring Soon"
                            : "Valid"
            };

        var result = query
            .OrderBy(x => x.IqamaExpiryDate)
            .ToList();

        ViewBag.Companies = _context.CompanyMasters
            .Select(c => new { c.CompanyId, c.CompanyName })
            .OrderBy(c => c.CompanyName)
            .ToList();

        ViewBag.Locations = _context.LocationMasters
            .Select(l => new { l.LocationId, l.LocationName })
            .OrderBy(l => l.LocationName)
            .ToList();

        return View(result);
    }

    // ======================================
    // EXPORT TO EXCEL
    // ======================================
    public IActionResult ExportIqamaExpiryReport(int? company, int? location)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        var list =
            (from e in _context.Employees
             join ed in _context.EmploymentDetails
                 on e.Id equals ed.EmployeeId
             join doc in _context.EmployeeDocuments
                 on e.Id equals doc.EmployeeId

             where ed.ResignationDate == null
                && doc.ExpiryDate != null
                && (!company.HasValue || ed.CompanyId == company.Value)
                && (!location.HasValue || ed.LocationId == location.Value)

             let expiryDate = doc.ExpiryDate.Value

             select new
             {
                 EmployeeID = e.EmployeeCode,
                 EmployeeName =
                     (e.FirstName ?? "") + " " +
                     (e.MiddleName ?? "") + " " +
                     (e.LastName ?? ""),
                 e.Nationality,
                 IqamaNumber = doc.DocumentValue,
                 IqamaExpiryDate = expiryDate,
                 DaysRemaining = expiryDate.DayNumber - today.DayNumber,
                 Status =
                     expiryDate < today
                         ? "Expired"
                         : expiryDate.DayNumber - today.DayNumber <= 30
                             ? "Expiring Soon"
                             : "Valid"
             }).ToList();

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("Iqama Expiry Report");

        string[] headers =
        {
            "Employee ID",
            "Employee Name",
            "Nationality",
            "Iqama Number",
            "Iqama Expiry Date",
            "Days Remaining",
            "Status"
        };

        for (int i = 0; i < headers.Length; i++)
            ws.Cells[1, i + 1].Value = headers[i];

        using (var range = ws.Cells[1, 1, 1, headers.Length])
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
        }

        int row = 2;
        foreach (var r in list)
        {
            ws.Cells[row, 1].Value = r.EmployeeID;
            ws.Cells[row, 2].Value = r.EmployeeName;
            ws.Cells[row, 3].Value = r.Nationality;
            ws.Cells[row, 4].Value = r.IqamaNumber;
            ws.Cells[row, 5].Value = r.IqamaExpiryDate.ToDateTime(TimeOnly.MinValue);
            ws.Cells[row, 6].Value = r.DaysRemaining;
            ws.Cells[row, 7].Value = r.Status;

            ws.Cells[row, 5].Style.Numberformat.Format = "dd-MMM-yyyy";
            ws.Cells[row, 7].Style.Font.Color.SetColor(
                r.Status == "Expired"
                    ? Color.Red
                    : r.Status == "Expiring Soon"
                        ? Color.Orange
                        : Color.Green
            );

            row++;
        }

        ws.Cells.AutoFitColumns();

        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Iqama_Expiry_Report.xlsx"
        );
    }
}
