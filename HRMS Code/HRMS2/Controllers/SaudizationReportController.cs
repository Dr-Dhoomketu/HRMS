//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Data.SqlClient;
//using OfficeOpenXml.Style;
//using OfficeOpenXml;
//using System.Data;
//using System.Drawing;


//public class SaudizationReportController : Controller
//{
//    private readonly IConfiguration _configuration;

//    public SaudizationReportController(IConfiguration configuration)
//    {
//        _configuration = configuration;
//    }

//    public IActionResult Index(int? company, int? location)
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        {
//            using (SqlCommand cmd = new SqlCommand())
//            {
//                cmd.Connection = con;
//                cmd.CommandType = CommandType.Text;

//                cmd.CommandText = @"
//SELECT
//    cm.CompanyName,
//    lm.LocationName,

//    COUNT(e.EmployeeCode) AS TotalEmployees,

//    SUM(CASE 
//            WHEN e.Nationality = 'Saudi' THEN 1 
//            ELSE 0 
//        END) AS SaudiEmployees,

//    SUM(CASE 
//            WHEN e.Nationality <> 'Saudi' THEN 1 
//            ELSE 0 
//        END) AS NonSaudiEmployees,

//    CAST(
//        SUM(CASE WHEN e.Nationality = 'Saudi' THEN 1 ELSE 0 END) * 100.0
//        / NULLIF(COUNT(e.EmployeeCode), 0)
//        AS DECIMAL(5,2)
//    ) AS SaudizationPercent,

//    30 AS TargetPercent,

//    CASE 
//        WHEN 
//            SUM(CASE WHEN e.Nationality = 'Saudi' THEN 1 ELSE 0 END) * 100.0
//            / NULLIF(COUNT(e.EmployeeCode), 0) >= 30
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

//                cmd.Parameters.AddWithValue("@CompanyId",
//                    company.HasValue ? company.Value : (object)DBNull.Value);

//                cmd.Parameters.AddWithValue("@LocationId",
//                    location.HasValue ? location.Value : (object)DBNull.Value);

//                SqlDataAdapter da = new SqlDataAdapter(cmd);
//                da.Fill(dt);
//            }
//        }

//        // 🔹 Bind dropdowns from MASTER tables
//        ViewBag.Companies = GetCompanyList();   // CompanyID, CompanyName
//        ViewBag.Locations = GetLocationList();  // LocationID, LocationName

//        return View(dt);
//    }


//    private DataTable GetCompanyList()
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        {
//            using (SqlDataAdapter da = new SqlDataAdapter(
//                "SELECT CompanyID, CompanyName FROM CompanyMasters", con))
//            {
//                da.Fill(dt);
//            }
//        }
//        return dt;
//    }

//    private DataTable GetLocationList()
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        {
//            using (SqlDataAdapter da = new SqlDataAdapter(
//                "SELECT LocationID, LocationName FROM LocationMasters", con))
//            {
//                da.Fill(dt);
//            }
//        }
//        return dt;
//    }

//    public IActionResult ExportSaudizationReport(int? company, int? location)
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        {
//            using (SqlCommand cmd = new SqlCommand())
//            {
//                cmd.Connection = con;
//                cmd.CommandType = CommandType.Text;

//                cmd.CommandText = @"
//            SELECT
//                cm.CompanyName,
//                lm.LocationName,

//                COUNT(e.EmployeeCode) AS TotalEmployees,

//                SUM(CASE WHEN e.Nationality = 'Saudi' THEN 1 ELSE 0 END) AS SaudiEmployees,

//                SUM(CASE WHEN e.Nationality <> 'Saudi' THEN 1 ELSE 0 END) AS NonSaudiEmployees,

//                CAST(
//                    SUM(CASE WHEN e.Nationality = 'Saudi' THEN 1 ELSE 0 END) * 100.0
//                    / NULLIF(COUNT(e.EmployeeCode), 0)
//                    AS DECIMAL(5,2)
//                ) AS SaudizationPercent,

//                30 AS TargetPercent,

//                CASE 
//                    WHEN 
//                        SUM(CASE WHEN e.Nationality = 'Saudi' THEN 1 ELSE 0 END) * 100.0
//                        / NULLIF(COUNT(e.EmployeeCode), 0) >= 30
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

//                cmd.Parameters.AddWithValue("@CompanyId",
//                    company.HasValue ? company.Value : (object)DBNull.Value);

//                cmd.Parameters.AddWithValue("@LocationId",
//                    location.HasValue ? location.Value : (object)DBNull.Value);

//                SqlDataAdapter da = new SqlDataAdapter(cmd);
//                da.Fill(dt);
//            }
//        }

//        // EPPlus License
//        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

//        using (var package = new ExcelPackage())
//        {
//            var ws = package.Workbook.Worksheets.Add("Saudization Report");

//            // 🔹 Header names
//            string[] headers = new string[]
//            {
//            "Company",
//            "Location",
//            "Total Employees",
//            "Saudi Employees",
//            "Non-Saudi Employees",
//            "Saudization %",
//            "Target %",
//            "Compliance Status"
//            };

//            // 🔹 Write headers
//            for (int i = 0; i < headers.Length; i++)
//            {
//                ws.Cells[1, i + 1].Value = headers[i];
//            }

//            // 🔹 Style header
//            using (var range = ws.Cells[1, 1, 1, headers.Length])
//            {
//                range.Style.Font.Bold = true;
//                range.Style.Fill.PatternType = ExcelFillStyle.Solid;
//                range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
//                range.Style.Border.BorderAround(ExcelBorderStyle.Thin);
//            }

//            // 🔹 Write data
//            int row = 2;

//            foreach (DataRow dr in dt.Rows)
//            {
//                ws.Cells[row, 1].Value = dr["CompanyName"];
//                ws.Cells[row, 2].Value = dr["LocationName"];
//                ws.Cells[row, 3].Value = dr["TotalEmployees"];
//                ws.Cells[row, 4].Value = dr["SaudiEmployees"];
//                ws.Cells[row, 5].Value = dr["NonSaudiEmployees"];
//                ws.Cells[row, 6].Value = dr["SaudizationPercent"];
//                ws.Cells[row, 7].Value = dr["TargetPercent"];
//                ws.Cells[row, 8].Value = dr["ComplianceStatus"];

//                // % formatting
//                ws.Cells[row, 6].Style.Numberformat.Format = "0.00";
//                ws.Cells[row, 7].Style.Numberformat.Format = "0.00";

//                // Compliance coloring
//                if (dr["ComplianceStatus"].ToString() == "Compliant")
//                {
//                    ws.Cells[row, 8].Style.Font.Color.SetColor(Color.Green);
//                }
//                else
//                {
//                    ws.Cells[row, 8].Style.Font.Color.SetColor(Color.Red);
//                }

//                row++;
//            }

//            ws.Cells.AutoFitColumns();

//            var bytes = package.GetAsByteArray();

//            return File(
//                bytes,
//                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
//                "Saudization_Report.xlsx"
//            );
//        }
//    }

//}


using Microsoft.AspNetCore.Mvc;
using HRMS2.Data;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using System.Linq;

public class SaudizationReportController : Controller
{
    private readonly HRMSDbContext _context;

    public SaudizationReportController(HRMSDbContext context)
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
                CompanyName = g.Key.CompanyName,
                LocationName = g.Key.LocationName,

                TotalEmployees = g.Count(),

                SaudiEmployees =
                    g.Count(x => x.Nationality == "Saudi"),

                NonSaudiEmployees =
                    g.Count(x => x.Nationality != "Saudi"),

                SaudizationPercent =
                    g.Count() == 0
                        ? 0
                        : decimal.Round(
                            (g.Count(x => x.Nationality == "Saudi") * 100.0m)
                            / g.Count(),
                            2
                        ),

                TargetPercent = 30,

                ComplianceStatus =
                    g.Count() == 0
                        ? "Non-Compliant"
                        : (
                            (g.Count(x => x.Nationality == "Saudi") * 100.0m)
                            / g.Count() >= 30
                            ? "Compliant"
                            : "Non-Compliant"
                        )
            };

        ViewBag.Data = data
            .OrderBy(x => x.CompanyName)
            .ThenBy(x => x.LocationName)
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


    public IActionResult ExportSaudizationReport(int? company, int? location)
    {
        var list =
            (from e in _context.Employees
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

             let total = g.Count()
             let saudi = g.Count(x => x.Nationality == "Saudi")
             let nonSaudi = g.Count(x => x.Nationality != "Saudi")
             let percent = total == 0 ? 0 : (saudi * 100.0m / total)

             select new
             {
                 g.Key.CompanyName,
                 g.Key.LocationName,
                 TotalEmployees = total,
                 SaudiEmployees = saudi,
                 NonSaudiEmployees = nonSaudi,
                 SaudizationPercent = decimal.Round(percent, 2),
                 TargetPercent = 30,
                 ComplianceStatus = percent >= 30 ? "Compliant" : "Non-Compliant"
             }).ToList();

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("Saudization Report");

        string[] headers =
        {
            "Company",
            "Location",
            "Total Employees",
            "Saudi Employees",
            "Non-Saudi Employees",
            "Saudization %",
            "Target %",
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
            ws.Cells[row, 1].Value = r.CompanyName;
            ws.Cells[row, 2].Value = r.LocationName;
            ws.Cells[row, 3].Value = r.TotalEmployees;
            ws.Cells[row, 4].Value = r.SaudiEmployees;
            ws.Cells[row, 5].Value = r.NonSaudiEmployees;
            ws.Cells[row, 6].Value = r.SaudizationPercent;
            ws.Cells[row, 7].Value = r.TargetPercent;
            ws.Cells[row, 8].Value = r.ComplianceStatus;

            ws.Cells[row, 6].Style.Numberformat.Format = "0.00";
            ws.Cells[row, 7].Style.Numberformat.Format = "0.00";

            ws.Cells[row, 8].Style.Font.Color.SetColor(
                r.ComplianceStatus == "Compliant"
                    ? Color.Green
                    : Color.Red);

            row++;
        }

        ws.Cells.AutoFitColumns();

        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Saudization_Report.xlsx"
        );
    }
}
