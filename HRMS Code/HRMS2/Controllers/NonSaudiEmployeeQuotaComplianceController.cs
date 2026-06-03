//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Data.SqlClient;
//using Microsoft.Extensions.Configuration;
//using OfficeOpenXml;
//using OfficeOpenXml.Style;
//using System.Data;
//using System.Drawing;

//public class NonSaudiEmployeeQuotaComplianceController : Controller
//{
//    private readonly IConfiguration _configuration;

//    public NonSaudiEmployeeQuotaComplianceController(IConfiguration configuration)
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
//            SELECT
//    cm.CompanyName AS Company,
//    lm.LocationName AS Location,

//    CAST(COUNT(e.EmployeeCode) * 0.70 AS INT) AS AllowedForeignQuota,

//    SUM(CASE 
//            WHEN e.Nationality <> 'Saudi' THEN 1 
//            ELSE 0 
//        END) AS CurrentForeignEmployees,

//    CAST(
//        (COUNT(e.EmployeeCode) * 0.70) -
//        SUM(CASE WHEN e.Nationality <> 'Saudi' THEN 1 ELSE 0 END)
//    AS INT) AS RemainingQuota,

//    CASE
//        WHEN 
//            SUM(CASE WHEN e.Nationality <> 'Saudi' THEN 1 ELSE 0 END)
//            <= COUNT(e.EmployeeCode) * 0.70
//        THEN 'Compliant'
//        ELSE 'Non-Compliant'
//    END AS ComplianceStatus

//FROM Employees e
//INNER JOIN EmploymentDetails ed
//    ON e.Id = ed.EmployeeId
//INNER JOIN CompanyMasters cm
//    ON ed.CompanyId = cm.CompanyID
//INNER JOIN LocationMasters lm
//    ON ed.LocationId = lm.LocationID

//WHERE
//    ed.ResignationDate IS NULL  
//    AND (@CompanyId IS NULL OR ed.CompanyId = @CompanyId)
//    AND (@LocationId IS NULL OR ed.LocationId = @LocationId)

//GROUP BY
//    cm.CompanyName,
//    lm.LocationName

//ORDER BY
//    cm.CompanyName,
//    lm.LocationName;";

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
//    public IActionResult ExportNonSaudiQuotaCompliance(int? company, int? location)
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
//                cm.CompanyName AS Company,
//                lm.LocationName AS Location,

//                CAST(COUNT(e.EmployeeCode) * 0.70 AS INT) AS AllowedForeignQuota,

//                SUM(CASE 
//                        WHEN e.Nationality <> 'Saudi' THEN 1 
//                        ELSE 0 
//                    END) AS CurrentForeignEmployees,

//                CAST(
//                    (COUNT(e.EmployeeCode) * 0.70) -
//                    SUM(CASE WHEN e.Nationality <> 'Saudi' THEN 1 ELSE 0 END)
//                AS INT) AS RemainingQuota,

//                CASE
//                    WHEN 
//                        SUM(CASE WHEN e.Nationality <> 'Saudi' THEN 1 ELSE 0 END)
//                        <= COUNT(e.EmployeeCode) * 0.70
//                    THEN 'Compliant'
//                    ELSE 'Non-Compliant'
//                END AS ComplianceStatus

//            FROM Employees e
//            INNER JOIN CompanyMasters cm ON e.Ref_CompanyId = cm.CompanyID
//            INNER JOIN LocationMasters lm ON e.Ref_LocationId = lm.LocationID

//            WHERE e.Active = 0
//              AND (@CompanyId IS NULL OR e.Ref_CompanyId = @CompanyId)
//              AND (@LocationId IS NULL OR e.Ref_LocationId = @LocationId)

//            GROUP BY cm.CompanyName, lm.LocationName
//            ORDER BY cm.CompanyName, lm.LocationName";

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
//            var ws = package.Workbook.Worksheets.Add("Non-Saudi Quota Compliance");

//            string[] headers =
//            {
//                "Company",
//                "Location",
//                "Allowed Foreign Quota",
//                "Current Foreign Employees",
//                "Remaining Quota",
//                "Compliance Status"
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
//                ws.Cells[row, 1].Value = dr["Company"];
//                ws.Cells[row, 2].Value = dr["Location"];
//                ws.Cells[row, 3].Value = dr["AllowedForeignQuota"];
//                ws.Cells[row, 4].Value = dr["CurrentForeignEmployees"];
//                ws.Cells[row, 5].Value = dr["RemainingQuota"];
//                ws.Cells[row, 6].Value = dr["ComplianceStatus"];

//                ws.Cells[row, 6].Style.Font.Color.SetColor(
//                    dr["ComplianceStatus"].ToString() == "Compliant"
//                        ? Color.Green
//                        : Color.Red
//                );

//                row++;
//            }

//            ws.Cells.AutoFitColumns();

//            return File(
//                package.GetAsByteArray(),
//                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
//                "Non_Saudi_Employee_Quota_Compliance.xlsx"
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
using System.Drawing;
using System.Linq;

public class NonSaudiEmployeeQuotaComplianceController : Controller
{
    private readonly HRMSDbContext _context;

    public NonSaudiEmployeeQuotaComplianceController(HRMSDbContext context)
    {
        _context = context;
    }

    // ======================================
    // INDEX
    // ======================================
    public IActionResult Index(int? company, int? location)
    {
        var data =
            from e in _context.Employees
            join ed in _context.EmploymentDetails
                on e.Id equals ed.EmployeeId
            join cm in _context.CompanyMasters
                on ed.CompanyId equals cm.CompanyId
            join lm in _context.LocationMasters
                on ed.LocationId equals lm.LocationId

            where ed.ResignationDate == null
               && (!company.HasValue || ed.CompanyId == company.Value)
               && (!location.HasValue || ed.LocationId == location.Value)

            group e by new
            {
                cm.CompanyName,
                lm.LocationName
            }
            into g

            select new
            {
                Company = g.Key.CompanyName,
                Location = g.Key.LocationName,

                AllowedForeignQuota = (int)(g.Count() * 0.70),

                CurrentForeignEmployees =
                    g.Count(x => x.Nationality != "Saudi"),

                RemainingQuota =
                    (int)((g.Count() * 0.70) -
                          g.Count(x => x.Nationality != "Saudi")),

                ComplianceStatus =
                    g.Count(x => x.Nationality != "Saudi")
                    <= g.Count() * 0.70
                        ? "Compliant"
                        : "Non-Compliant"
            };

        ViewBag.Data = data
            .OrderBy(x => x.Company)
            .ThenBy(x => x.Location)
            .ToList();

        ViewBag.Companies = _context.CompanyMasters
            .Select(c => new { c.CompanyId, c.CompanyName })
            .OrderBy(c => c.CompanyName)
            .ToList();

        ViewBag.Locations = _context.LocationMasters
            .Select(l => new { l.LocationId, l.LocationName })
            .OrderBy(l => l.LocationName)
            .ToList();

        return View();
    }

    // ======================================
    // EXPORT TO EXCEL (EF)
    // ======================================
    public IActionResult ExportNonSaudiQuotaCompliance(int? company, int? location)
    {
        var data =
            from e in _context.Employees
            join ed in _context.EmploymentDetails
                on e.Id equals ed.EmployeeId
            join cm in _context.CompanyMasters
                on ed.CompanyId equals cm.CompanyId
            join lm in _context.LocationMasters
                on ed.LocationId equals lm.LocationId

            where ed.ResignationDate == null
               && (!company.HasValue || ed.CompanyId == company.Value)
               && (!location.HasValue || ed.LocationId == location.Value)

            group e by new
            {
                cm.CompanyName,
                lm.LocationName
            }
            into g

            select new
            {
                Company = g.Key.CompanyName,
                Location = g.Key.LocationName,
                AllowedForeignQuota = (int)(g.Count() * 0.70),
                CurrentForeignEmployees =
                    g.Count(x => x.Nationality != "Saudi"),
                RemainingQuota =
                    (int)((g.Count() * 0.70) -
                          g.Count(x => x.Nationality != "Saudi")),
                ComplianceStatus =
                    g.Count(x => x.Nationality != "Saudi")
                    <= g.Count() * 0.70
                        ? "Compliant"
                        : "Non-Compliant"
            };

        var list = data.ToList();

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("Non-Saudi Quota Compliance");

        string[] headers =
        {
            "Company",
            "Location",
            "Allowed Foreign Quota",
            "Current Foreign Employees",
            "Remaining Quota",
            "Compliance Status"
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
        foreach (var r in list)
        {
            ws.Cells[row, 1].Value = r.Company;
            ws.Cells[row, 2].Value = r.Location;
            ws.Cells[row, 3].Value = r.AllowedForeignQuota;
            ws.Cells[row, 4].Value = r.CurrentForeignEmployees;
            ws.Cells[row, 5].Value = r.RemainingQuota;
            ws.Cells[row, 6].Value = r.ComplianceStatus;

            ws.Cells[row, 6].Style.Font.Color.SetColor(
                r.ComplianceStatus == "Compliant"
                    ? Color.Green
                    : Color.Red);

            row++;
        }

        ws.Cells.AutoFitColumns();

        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Non_Saudi_Employee_Quota_Compliance.xlsx"
        );
    }
}
