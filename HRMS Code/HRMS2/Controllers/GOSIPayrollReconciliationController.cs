//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Data.SqlClient;
//using Microsoft.Extensions.Configuration;
//using OfficeOpenXml.Style;
//using OfficeOpenXml;
//using System.Configuration;
//using System.Data;
//using System.Drawing;

//namespace HRMS2.Controllers
//{
//    public class GOSIPayrollReconciliationController : Controller
//    {
//        private readonly IConfiguration _configuration;

//        public GOSIPayrollReconciliationController(IConfiguration configuration)
//        {
//            _configuration = configuration;
//        }

//        public IActionResult Index(
//            int? month,
//            int? year,
//            int? companyId,
//            int? locationId)
//        {
//            // ✅ LOAD DROPDOWNS (MANDATORY)
//            ViewBag.Companies = GetCompanies();
//            ViewBag.Locations = GetLocations();

//            // ✅ LOAD REPORT DATA
//            DataTable dt = GetReport(month, year, companyId, locationId);

//            // ✅ PASS MODEL
//            return View(dt);
//        }

//        // ================= REPORT =================
//        private DataTable GetReport(
//            int? month,
//            int? year,
//            int? companyId,
//            int? locationId)
//        {
//            DataTable dt = new DataTable();

//            using (SqlConnection con = new SqlConnection(
//                _configuration.GetConnectionString("HRMSConnection")))
//            using (SqlCommand cmd = new SqlCommand())
//            {
//                cmd.Connection = con;
//                cmd.CommandType = CommandType.Text;

//                cmd.CommandText = @"
//;WITH GrossCTE AS (
//    SELECT
//        psd.EmployeeCode,
//        MAX(psd.Amount) AS PayrollSalary
//    FROM PayrollSalaryDetails psd
//    WHERE (@Month IS NULL OR psd.Month = @Month)
//      AND (@Year  IS NULL OR psd.Year  = @Year)
//      AND psd.HeadName IN ('Gross', 'GrossSalary')
//    GROUP BY psd.EmployeeCode
//),
//CalculatedGOSI AS (
//    SELECT
//        EmployeeCode,
//        ROUND(PayrollSalary * 0.10, 2) AS GOSISalary
//    FROM GrossCTE
//)
//SELECT
//    e.EmployeeCode AS [Employee ID],
//    LTRIM(RTRIM(CONCAT(e.FirstName,' ',e.MiddleName,' ',e.LastName))) AS [Employee Name],
//    g.PayrollSalary AS [Payroll Salary],
//    ISNULL(MAX(CASE WHEN psd.HeadName = 'GOSI_EMP' THEN psd.Amount END),0) AS [GOSI Salary],
//    ISNULL(MAX(CASE WHEN psd.HeadName = 'GOSI_EMP' THEN psd.Amount END),0)
//        - c.GOSISalary AS [Difference Amount],
//    CASE
//        WHEN ABS(
//            ISNULL(MAX(CASE WHEN psd.HeadName = 'GOSI_EMP' THEN psd.Amount END),0)
//            - c.GOSISalary
//        ) < 1
//        THEN 'Matched'
//        ELSE 'Mismatch'
//    END AS [Match Status]
//FROM Employees e
//INNER JOIN EmploymentDetails ed
//        ON ed.EmployeeId = e.EmployeeCode
//INNER JOIN GrossCTE g
//        ON g.EmployeeCode = e.EmployeeCode
//INNER JOIN CalculatedGOSI c
//        ON c.EmployeeCode = e.EmployeeCode
//LEFT JOIN PayrollSalaryDetails psd
//       ON psd.EmployeeCode = e.EmployeeCode
//      AND (@Month IS NULL OR psd.Month = @Month)
//      AND (@Year  IS NULL OR psd.Year  = @Year)
//WHERE ed.LastWorkingDate IS NULL  
//  AND (@CompanyId  IS NULL OR ed.CompanyId  = @CompanyId)
//  AND (@LocationId IS NULL OR ed.LocationId = @LocationId)
//GROUP BY
//    e.EmployeeCode,
//    e.FirstName,
//    e.MiddleName,
//    e.LastName,
//    g.PayrollSalary,
//    c.GOSISalary
//ORDER BY e.EmployeeCode;
//";

//                cmd.Parameters.AddWithValue("@Month", (object?)month ?? DBNull.Value);
//                cmd.Parameters.AddWithValue("@Year", (object?)year ?? DBNull.Value);
//                cmd.Parameters.AddWithValue("@CompanyId", (object?)companyId ?? DBNull.Value);
//                cmd.Parameters.AddWithValue("@LocationId", (object?)locationId ?? DBNull.Value);

//                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
//                {
//                    da.Fill(dt);
//                }
//            }

//            return dt;
//        }


//public IActionResult ExportGOSIPayrollReconciliationReport(
//    int? month,
//    int? year,
//    int? companyId,
//    int? locationId)
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        using (SqlCommand cmd = new SqlCommand())
//        {
//            cmd.Connection = con;
//            cmd.CommandType = CommandType.Text;

//            cmd.CommandText = @"
//;WITH GrossCTE AS (
//    SELECT
//        psd.EmployeeCode,
//        MAX(psd.Amount) AS PayrollSalary
//    FROM PayrollSalaryDetails psd
//    WHERE (@Month IS NULL OR psd.Month = @Month)
//      AND (@Year  IS NULL OR psd.Year  = @Year)
//      AND psd.HeadName IN ('Gross', 'GrossSalary')
//    GROUP BY psd.EmployeeCode
//),
//CalculatedGOSI AS (
//    SELECT
//        EmployeeCode,
//        ROUND(PayrollSalary * 0.10, 2) AS GOSISalary
//    FROM GrossCTE
//)
//SELECT
//    e.EmployeeCode AS EmployeeID,
//    LTRIM(RTRIM(CONCAT(e.FirstName,' ',e.MiddleName,' ',e.LastName))) AS EmployeeName,
//    g.PayrollSalary,
//    ISNULL(MAX(CASE WHEN psd.HeadName = 'GOSI_EMP' THEN psd.Amount END),0) AS GOSISalary,
//    ISNULL(MAX(CASE WHEN psd.HeadName = 'GOSI_EMP' THEN psd.Amount END),0)
//        - c.GOSISalary AS DifferenceAmount,
//    CASE
//        WHEN ABS(
//            ISNULL(MAX(CASE WHEN psd.HeadName = 'GOSI_EMP' THEN psd.Amount END),0)
//            - c.GOSISalary
//        ) < 1
//        THEN 'Matched'
//        ELSE 'Mismatch'
//    END AS MatchStatus
//FROM Employees e
//INNER JOIN GrossCTE g ON g.EmployeeCode = e.EmployeeCode
//INNER JOIN CalculatedGOSI c ON c.EmployeeCode = e.EmployeeCode
//LEFT JOIN PayrollSalaryDetails psd
//       ON psd.EmployeeCode = e.EmployeeCode
//      AND (@Month IS NULL OR psd.Month = @Month)
//      AND (@Year  IS NULL OR psd.Year  = @Year)
//WHERE e.Active = 0
//  AND (@CompanyId IS NULL OR e.Ref_CompanyId = @CompanyId)
//  AND (@LocationId IS NULL OR e.Ref_LocationId = @LocationId)
//GROUP BY
//    e.EmployeeCode,
//    e.FirstName,
//    e.MiddleName,
//    e.LastName,
//    g.PayrollSalary,
//    c.GOSISalary
//ORDER BY e.EmployeeCode;";

//            cmd.Parameters.AddWithValue("@Month", (object?)month ?? DBNull.Value);
//            cmd.Parameters.AddWithValue("@Year", (object?)year ?? DBNull.Value);
//            cmd.Parameters.AddWithValue("@CompanyId", (object?)companyId ?? DBNull.Value);
//            cmd.Parameters.AddWithValue("@LocationId", (object?)locationId ?? DBNull.Value);

//            SqlDataAdapter da = new SqlDataAdapter(cmd);
//            da.Fill(dt);
//        }

//        // ================= EXCEL =================
//        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

//        using (var package = new ExcelPackage())
//        {
//            var ws = package.Workbook.Worksheets.Add("GOSI Reconciliation");

//            string[] headers =
//            {
//            "Employee ID",
//            "Employee Name",
//            "Payroll Salary",
//            "GOSI Salary",
//            "Difference Amount",
//            "Match Status"
//        };

//            // ===== HEADER =====
//            for (int i = 0; i < headers.Length; i++)
//                ws.Cells[1, i + 1].Value = headers[i];

//            using (var range = ws.Cells[1, 1, 1, headers.Length])
//            {
//                range.Style.Font.Bold = true;
//                range.Style.Fill.PatternType = ExcelFillStyle.Solid;
//                range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
//                range.Style.Border.BorderAround(ExcelBorderStyle.Thin);
//            }

//            // ===== DATA =====
//            int row = 2;
//            foreach (DataRow dr in dt.Rows)
//            {
//                ws.Cells[row, 1].Value = dr["EmployeeID"];
//                ws.Cells[row, 2].Value = dr["EmployeeName"];
//                ws.Cells[row, 3].Value = dr["PayrollSalary"];
//                ws.Cells[row, 4].Value = dr["GOSISalary"];
//                ws.Cells[row, 5].Value = dr["DifferenceAmount"];
//                ws.Cells[row, 6].Value = dr["MatchStatus"];

//                ws.Cells[row, 3, row, 5].Style.Numberformat.Format = "#,##0.00";

//                if (dr["MatchStatus"].ToString() == "Mismatch")
//                {
//                    ws.Cells[row, 6].Style.Font.Color.SetColor(Color.Red);
//                    ws.Cells[row, 6].Style.Font.Bold = true;
//                }

//                row++;
//            }

//            ws.Cells.AutoFitColumns();

//            return File(
//                package.GetAsByteArray(),
//                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
//                $"GOSI_Payroll_Reconciliation_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
//            );
//        }
//    }



//    // ================= DROPDOWNS =================
//    private DataTable GetCompanies()
//        {
//            DataTable dt = new DataTable();

//            using SqlConnection con = new SqlConnection(
//                _configuration.GetConnectionString("HRMSConnection"));
//            using SqlCommand cmd = new SqlCommand(
//                "SELECT CompanyID, CompanyName FROM CompanyMasters ORDER BY CompanyName", con);
//            using SqlDataAdapter da = new SqlDataAdapter(cmd);

//            da.Fill(dt);
//            return dt;
//        }

//        private DataTable GetLocations()
//        {
//            DataTable dt = new DataTable();

//            using SqlConnection con = new SqlConnection(
//                _configuration.GetConnectionString("HRMSConnection"));
//            using SqlCommand cmd = new SqlCommand(
//                "SELECT LocationID, LocationName FROM LocationMasters ORDER BY LocationName", con);
//            using SqlDataAdapter da = new SqlDataAdapter(cmd);

//            da.Fill(dt);
//            return dt;
//        }
//    }
//}



using Microsoft.AspNetCore.Mvc;
using HRMS2.Data;
using System;
using System.Linq;

namespace HRMS2.Controllers
{
    public class GOSIPayrollReconciliationController : Controller
    {
        private readonly HRMSDbContext _context;

        public GOSIPayrollReconciliationController(HRMSDbContext context)
        {
            _context = context;
        }

        // ======================================
        // INDEX
        // ======================================
        public IActionResult Index(
            int? month,
            int? year,
            int? companyId,
            int? locationId)
        {
            // ================= DROPDOWNS =================
            ViewBag.Companies = _context.CompanyMasters
                .Select(c => new { c.CompanyId, c.CompanyName })
                .OrderBy(c => c.CompanyName)
                .ToList();

            ViewBag.Locations = _context.LocationMasters
                .Select(l => new { l.LocationId, l.LocationName })
                .OrderBy(l => l.LocationName)
                .ToList();

            ViewBag.Month = month;
            ViewBag.Year = year;

            // =====================================================
            // STEP 1: SERVER-SIDE QUERY (EF TRANSLATABLE)
            // =====================================================
            var rawData =
                (from e in _context.Employees
                 join ed in _context.EmploymentDetails
                     on e.Id equals ed.EmployeeId
                 join psd in _context.PayrollSalaryDetails
                     on e.Id equals psd.EmployeeId

                 where ed.LastWorkingDate == null
                    && (month == null || psd.Month == month)
                    && (year == null || psd.Year == year)
                    && (companyId == null || ed.CompanyId == companyId)
                    && (locationId == null || ed.LocationId == locationId)
                    && (
                        psd.HeadName == "Gross" ||
                        psd.HeadName == "GrossSalary" ||
                        psd.HeadName == "GOSI_EMP"
                    )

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
                     EmployeeID = g.Key.EmployeeCode,

                     EmployeeName =
                         (g.Key.FirstName ?? "") + " " +
                         (g.Key.MiddleName ?? "") + " " +
                         (g.Key.LastName ?? ""),

                     PayrollSalary =
                         g.Where(x =>
                                 x.HeadName == "Gross" ||
                                 x.HeadName == "GrossSalary")
                          .Max(x => (decimal?)x.Amount) ?? 0,

                     ActualGOSI =
                         g.Where(x => x.HeadName == "GOSI_EMP")
                          .Max(x => (decimal?)x.Amount) ?? 0
                 })
                .ToList();   // 🔥 MATERIALIZE HERE (IMPORTANT)

            // =====================================================
            // STEP 2: CLIENT-SIDE CALCULATION (SAFE)
            // =====================================================
            var result =
                rawData
                .Select(x =>
                {
                    decimal calculatedGOSI = x.PayrollSalary * 0.10m;
                    decimal diff = x.ActualGOSI - calculatedGOSI;

                    return new
                    {
                        x.EmployeeID,
                        x.EmployeeName,
                        PayrollSalary = x.PayrollSalary,
                        GOSISalary = x.ActualGOSI,
                        DifferenceAmount = diff,
                        MatchStatus =
                            Math.Abs(diff) < 1
                                ? "Matched"
                                : "Mismatch"
                    };
                })
                .OrderBy(x => x.EmployeeID)
                .ToList();

            return View(result);
        }
    }
}
