using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;

namespace HRMS2.Controllers
{
    public class SalaryRegisterController : Controller
    {
        private readonly HRMSDbContext _context;

        public SalaryRegisterController(HRMSDbContext context)
        {
            _context = context;
        }

        // ================= COMMON REPORT METHOD =================
        private List<dynamic> GetSalaryReport(int month, int year, int companyId, int locationId)
        {
            var employees = (
                from e in _context.Employees
                join ed in _context.EmploymentDetails on e.Id equals ed.EmployeeId
                join dm in _context.DesignationMasters on ed.DesignationId equals dm.DesigId
                join pm in _context.PayrollMonthly on e.EmployeeCode equals pm.EmployeeCode
                where pm.Month == month
                   && pm.Year == year
                   && ed.CompanyId == companyId
                   && ed.LocationId == locationId
                   && ed.ResignationDate == null
                select new
                {
                    e.Id,
                    Name = e.FirstName + " " + e.LastName,
                    dm.DesignationName,
                    pm.AbsentDays,
                    ed.DateOfJoining
                }).ToList();

            var salaryHeads = _context.PayrollSalaryDetails
                .Where(x => x.Month == month && x.Year == year)
                .ToList();

            var deductionHeads = _context.PayrollEmployeeDeductions
                .Where(x => x.Month == month &&
                            x.Year == year &&
                            x.CompanyId == companyId &&
                            x.LocationId == locationId)
                .ToList();

            var report = employees.Select(emp =>
            {
                var empSalary = salaryHeads.Where(x => x.EmployeeId == emp.Id);
                var empDeduction = deductionHeads.Where(x => x.EmployeeId == emp.Id);

                decimal basic = empSalary.Where(x => x.HeadName == "Basic").Sum(x => (decimal?)x.Amount) ?? 0;
                decimal gross = empSalary.Where(x => x.HeadName == "Gross").Sum(x => (decimal?)x.Amount) ?? 0;
                decimal gosi = empSalary.Where(x => x.HeadName == "Gosi").Sum(x => (decimal?)x.Amount) ?? 0;
                decimal loan = empDeduction.Where(x => x.HeadName == "Loan/Advance").Sum(x => (decimal?)x.Amount) ?? 0;

                decimal netSalary = gross - (gosi + loan);

                return new
                {
                    emp.Id,
                    emp.Name,
                    emp.DesignationName,
                    BasicSalary = basic,
                    GrossSalary = gross,
                    LoanAdvance = loan,
                    NetSalary = netSalary,
                    emp.AbsentDays,
                    emp.DateOfJoining
                };
            }).Cast<dynamic>().ToList();

            return report;
        }

        // ================= INDEX =================
        public IActionResult Index(int? month, int? year, int? companyId, int? locationId)
        {
            ViewBag.Companies = _context.CompanyMasters.Where(x => x.IsActive).ToList();
            ViewBag.Locations = _context.LocationMasters.Where(x => x.IsActive).ToList();

            if (!month.HasValue || !year.HasValue || !companyId.HasValue || !locationId.HasValue)
                return View();

            var report = GetSalaryReport(month.Value, year.Value, companyId.Value, locationId.Value);

            ViewBag.SalaryData = report;

            ViewBag.Month = month;
            ViewBag.Year = year;
            ViewBag.CompanyId = companyId;
            ViewBag.LocationId = locationId;

            return View();
        }

        // ================= EXPORT =================
        public IActionResult ExportSalaryRegister(int month, int year, int companyId, int locationId)
        {
            var report = GetSalaryReport(month, year, companyId, locationId);

            if (!report.Any())
                return RedirectToAction("Index");

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Salary Register");

            var first = report.First();
            var props = first.GetType().GetProperties();

            // Header
            for (int i = 0; i < props.Length; i++)
            {
                ws.Cells[1, i + 1].Value = props[i].Name;
                ws.Cells[1, i + 1].Style.Font.Bold = true;
                ws.Cells[1, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[1, i + 1].Style.Fill.BackgroundColor.SetColor(Color.LightGray);
            }

            // Data
            int row = 2;
            foreach (var item in report)
            {
                for (int col = 0; col < props.Length; col++)
                {
                    ws.Cells[row, col + 1].Value = props[col].GetValue(item);
                }
                row++;
            }

            ws.Cells.AutoFitColumns();

            return File(
                package.GetAsByteArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"SalaryRegister_{month}_{year}.xlsx");
        }
    }
}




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

//    public class SalaryRegisterController : Controller
//    {
//        private readonly IConfiguration _configuration;

//        public SalaryRegisterController(IConfiguration configuration)
//        {
//            _configuration = configuration;
//        }

//        // =====================================================
//        // Salary Register (GET ONLY – Runtime Data)
//        // URL:
//        // /All_Reports/SalaryRegister
//        // /All_Reports/SalaryRegister?month=1&year=2026&companyId=6&locationId=37
//        // =====================================================

//        public IActionResult Index(
//            int? month,
//            int? year,
//            int? companyId,
//            int? locationId)
//        {
//            // 🔹 ALWAYS load dropdown data
//            ViewBag.Companies = GetCompanyList();
//            ViewBag.Locations = GetLocationList();

//            // 🔹 Do not load report until all filters selected
//            if (!month.HasValue || !year.HasValue || !companyId.HasValue || !locationId.HasValue)
//            {
//                ViewBag.SalaryData = null;
//                return View("~/Views/SalaryRegister/Index.cshtml");
//            }

//            DataTable dt = new DataTable();

//            using (SqlConnection con = new SqlConnection(
//                _configuration.GetConnectionString("HRMSConnection")))
//            {
//                using (SqlCommand cmd = new SqlCommand())
//                {
//                    cmd.Connection = con;
//                    cmd.CommandType = CommandType.Text;

//                    cmd.CommandText = @"
//                    WITH SalaryPivot AS
//(
//    SELECT *
//    FROM
//    (
//        SELECT EmployeeCode, HeadName, Amount
//        FROM PayrollSalaryDetails
//        WHERE Month = @Month
//          AND Year = @Year
//    ) src
//    PIVOT
//    (
//        SUM(Amount)
//        FOR HeadName IN
//        (
//            [Basic],
//            [HousingAllowance],
//            [OtherEarnings],
//            [Gross],
//            [Gosi],
//            [Others]
//        )
//    ) p
//),
//DeductionPivot AS
//(
//    SELECT *
//    FROM
//    (
//        SELECT EmployeeCode, HeadName, Amount
//        FROM PayrollEmployeeDeductions
//        WHERE Month = @Month
//          AND Year = @Year
//          AND CompanyId = @CompanyId
//          AND LocationId = @LocationId
//    ) src
//    PIVOT
//    (
//        SUM(Amount)
//        FOR HeadName IN
//        (
//            [Loan/Advance],
//            [Traffic Violation],
//            [Other Deduction]
//        )
//    ) p
//)
//SELECT
//    ROW_NUMBER() OVER (ORDER BY e.EmployeeCode) AS [SL No],
//    e.EmployeeCode AS [Iqama / ID No],
//    e.FirstName + ' ' + ISNULL(e.LastName,'') AS [Name],
//    dm.DesignationName AS [Designation],

//    ISNULL(sp.Basic,0) AS [Basic Salary],
//    ISNULL(sp.HousingAllowance,0) AS [Housing Allowance],
//    ISNULL(sp.OtherEarnings,0) AS [Other Earnings],
//    ISNULL(sp.Gross,0) AS [Gross Salary],

//    0 AS [Allowance July 25],
//    ISNULL(sp.Gross,0) AS [Total after adding other Allowance],

//    0 AS [Absence Deduction],
//    ISNULL(sp.Gross,0) AS [Total Salary after absence deduction],

//    ISNULL(dp.[Loan/Advance],0) AS [Loan / Advance],
//    ISNULL(sp.Gosi,0) AS [GOSI],
//    ISNULL(dp.[Traffic Violation],0) AS [Traffic Violation],
//    ISNULL(dp.[Other Deduction],0) AS [Other Deduction],

//    (
//        ISNULL(dp.[Loan/Advance],0) +
//        ISNULL(sp.Gosi,0) +
//        ISNULL(dp.[Traffic Violation],0) +
//        ISNULL(dp.[Other Deduction],0)
//    ) AS [Total Deductions],

//    (
//        ISNULL(sp.Gross,0) -
//        (
//            ISNULL(dp.[Loan/Advance],0) +
//            ISNULL(sp.Gosi,0) +
//            ISNULL(dp.[Traffic Violation],0) +
//            ISNULL(dp.[Other Deduction],0)
//        )
//    ) AS [Net Salary],

//    pm.AbsentDays AS [No of days absent],
//    ed.DateOfJoining AS [Date of Join]

//FROM Employees e
//INNER JOIN EmploymentDetails ed
//    ON e.Id = ed.EmployeeId
//INNER JOIN DesignationMasters dm
//    ON ed.DesignationId = dm.DesigId
//INNER JOIN PayrollMonthly pm
//    ON e.EmployeeCode = pm.EmployeeCode
//   AND pm.Month = @Month
//   AND pm.Year = @Year
//LEFT JOIN SalaryPivot sp
//    ON e.EmployeeCode = sp.EmployeeCode
//LEFT JOIN DeductionPivot dp
//    ON e.EmployeeCode = dp.EmployeeCode

//WHERE
//    ed.CompanyId = @CompanyId
//    AND ed.LocationId = @LocationId
//    AND ed.ResignationDate IS NULL   

//ORDER BY e.EmployeeCode;
//";

//                    cmd.Parameters.AddWithValue("@Month", month.Value);
//                    cmd.Parameters.AddWithValue("@Year", year.Value);
//                    cmd.Parameters.AddWithValue("@CompanyId", companyId.Value);
//                    cmd.Parameters.AddWithValue("@LocationId", locationId.Value);

//                    new SqlDataAdapter(cmd).Fill(dt);
//                }
//            }

//            ViewBag.SalaryData = dt;
//            ViewBag.Month = month;
//            ViewBag.Year = year;
//            ViewBag.CompanyId = companyId;
//            ViewBag.LocationId = locationId;

//            return View("~/Views/SalaryRegister/Index.cshtml");
//        }

//        // =========================
//        // Dropdown helpers
//        // =========================
//        private DataTable GetCompanyList()
//        {
//            DataTable dt = new DataTable();
//            using (SqlConnection con = new SqlConnection(
//                _configuration.GetConnectionString("HRMSConnection")))
//            {
//                new SqlDataAdapter(
//                    "SELECT CompanyID, CompanyName FROM CompanyMasters WHERE IsActive = 1",
//                    con).Fill(dt);
//            }
//            return dt;
//        }

//        private DataTable GetLocationList()
//        {
//            DataTable dt = new DataTable();
//            using (SqlConnection con = new SqlConnection(
//                _configuration.GetConnectionString("HRMSConnection")))
//            {
//                new SqlDataAdapter(
//                    "SELECT LocationID, LocationName FROM LocationMasters WHERE IsActive = 1",
//                    con).Fill(dt);
//            }
//            return dt;
//        }



//public IActionResult ExportSalaryRegister(
//    int month,
//    int year,
//    int companyId,
//    int locationId)
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        {
//            using (SqlCommand cmd = new SqlCommand())
//            {
//                cmd.Connection = con;
//                cmd.CommandType = CommandType.Text;

//                // 🔹 SAME QUERY AS GRID
//                cmd.CommandText = @"
//            WITH SalaryPivot AS
//            (
//                SELECT *
//                FROM
//                (
//                    SELECT EmployeeCode, HeadName, Amount
//                    FROM PayrollSalaryDetails
//                    WHERE Month = @Month AND Year = @Year
//                ) src
//                PIVOT
//                (
//                    SUM(Amount)
//                    FOR HeadName IN
//                    (
//                        [Basic],
//                        [HousingAllowance],
//                        [OtherEarnings],
//                        [Gross],
//                        [Gosi],
//                        [Others]
//                    )
//                ) p
//            ),
//            DeductionPivot AS
//            (
//                SELECT *
//                FROM
//                (
//                    SELECT EmployeeCode, HeadName, Amount
//                    FROM PayrollEmployeeDeductions
//                    WHERE Month = @Month
//                      AND Year = @Year
//                      AND CompanyId = @CompanyId
//                      AND LocationId = @LocationId
//                ) src
//                PIVOT
//                (
//                    SUM(Amount)
//                    FOR HeadName IN
//                    (
//                        [Loan/Advance],
//                        [Traffic Violation],
//                        [Other Deduction]
//                    )
//                ) p
//            )
//            SELECT
//                ROW_NUMBER() OVER (ORDER BY e.EmployeeCode) AS [SL No],
//                e.EmployeeCode AS [Iqama / ID No],
//                e.FirstName + ' ' + ISNULL(e.LastName,'') AS [Name],
//                e.Designation,
//                ISNULL(sp.Basic,0) AS [Basic Salary],
//                ISNULL(sp.HousingAllowance,0) AS [Housing Allowance],
//                ISNULL(sp.OtherEarnings,0) AS [Other Earnings],
//                ISNULL(sp.Gross,0) AS [Gross Salary],
//                0 AS [Allowance July 25],
//                ISNULL(sp.Gross,0) AS [Total after adding other Allowance],
//                0 AS [Absence Deduction],
//                ISNULL(sp.Gross,0) AS [Total Salary after absence deduction],
//                ISNULL(dp.[Loan/Advance],0) AS [Loan / Advance],
//                ISNULL(sp.Gosi,0) AS [GOSI],
//                ISNULL(dp.[Traffic Violation],0) AS [Traffic Violation],
//                ISNULL(dp.[Other Deduction],0) AS [Other Deduction],
//                (
//                    ISNULL(dp.[Loan/Advance],0) +
//                    ISNULL(sp.Gosi,0) +
//                    ISNULL(dp.[Traffic Violation],0) +
//                    ISNULL(dp.[Other Deduction],0)
//                ) AS [Total Deductions],
//                (
//                    ISNULL(sp.Gross,0) -
//                    (
//                        ISNULL(dp.[Loan/Advance],0) +
//                        ISNULL(sp.Gosi,0) +
//                        ISNULL(dp.[Traffic Violation],0) +
//                        ISNULL(dp.[Other Deduction],0)
//                    )
//                ) AS [Net Salary],
//                pm.AbsentDays AS [No of days absent],
//                e.DOJ AS [Date of Join]
//            FROM Employees e
//            INNER JOIN PayrollMonthly pm
//                ON e.EmployeeCode = pm.EmployeeCode
//               AND pm.Month = @Month
//               AND pm.Year = @Year
//            LEFT JOIN SalaryPivot sp ON e.EmployeeCode = sp.EmployeeCode
//            LEFT JOIN DeductionPivot dp ON e.EmployeeCode = dp.EmployeeCode
//            WHERE e.Ref_CompanyId = @CompanyId
//              AND e.Ref_LocationId = @LocationId
//            ORDER BY e.EmployeeCode;";

//                cmd.Parameters.AddWithValue("@Month", month);
//                cmd.Parameters.AddWithValue("@Year", year);
//                cmd.Parameters.AddWithValue("@CompanyId", companyId);
//                cmd.Parameters.AddWithValue("@LocationId", locationId);

//                new SqlDataAdapter(cmd).Fill(dt);
//            }
//        }

//        // ================= EXCEL =================
//        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

//        using var package = new ExcelPackage();
//        var ws = package.Workbook.Worksheets.Add("Salary Register");

//        // Header
//        for (int i = 0; i < dt.Columns.Count; i++)
//        {
//            ws.Cells[1, i + 1].Value = dt.Columns[i].ColumnName;
//            ws.Cells[1, i + 1].Style.Font.Bold = true;
//            ws.Cells[1, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
//            ws.Cells[1, i + 1].Style.Fill.BackgroundColor.SetColor(Color.LightGray);
//            ws.Cells[1, i + 1].Style.Border.BorderAround(ExcelBorderStyle.Thin);
//        }

//        // Data
//        for (int r = 0; r < dt.Rows.Count; r++)
//        {
//            for (int c = 0; c < dt.Columns.Count; c++)
//            {
//                ws.Cells[r + 2, c + 1].Value = dt.Rows[r][c];
//            }
//        }

//        ws.Cells.AutoFitColumns();

//        return File(
//            package.GetAsByteArray(),
//            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
//            $"SalaryRegister_{month}_{year}.xlsx"
//        );
//    }

//    }
//}
