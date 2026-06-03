using System.Data;
using DocumentFormat.OpenXml.Drawing;
using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;

namespace HRMS2.Controllers
{
    public class OvertimeReportController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly HRMSDbContext _db;
        public OvertimeReportController(IConfiguration configuration,HRMSDbContext db)
        {
            _configuration = configuration;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            _db = db;
        }

        // =====================================================
        // INDEX – OT REPORT
        // URL: /OvertimeReport
        // =====================================================
        [HttpGet]
        public IActionResult Index(int? month, int? year)
        {
            ViewBag.Years = GetYears();

            // First page load → no query
            if (!month.HasValue || !year.HasValue)
            {
                return View(new DataTable());
            }

            DataTable dt = GetOTReportData(month.Value, year.Value);
            return View(dt);
        }

        // =====================================================
        // EXPORT – OT REPORT
        // =====================================================
        [HttpGet]
        public IActionResult Export(int? month, int? year)
        {
            if (!month.HasValue || !year.HasValue)
            {
                return RedirectToAction(nameof(Index));
            }

            DataTable dt = GetOTReportData(month.Value, year.Value);

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Overtime Report");
            ws.Cells["A1"].LoadFromDataTable(dt, true);
            ws.Cells.AutoFitColumns();

            var stream = new MemoryStream();
            package.SaveAs(stream);
            stream.Position = 0;

            return File(
                stream,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Overtime_Report_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
            );
        }


        private DataTable GetOTReportData(int month, int year)
        {
            DataTable dt = new DataTable();

            using SqlConnection con =
                new SqlConnection(_configuration.GetConnectionString("HRMSConnection"));

            string query = @"
            ;WITH OTBase AS
            (
                SELECT
                    ot.EmployeeCode,
                    DAY(ot.FromDate) AS DayNo,

                    -- OT Hours
                    ISNULL(
                        ot.ActualHours,
                        CASE 
                            WHEN sm.IsNightShift = 1 AND sm.EndTime < sm.StartTime
                            THEN DATEDIFF(MINUTE, sm.StartTime, DATEADD(DAY,1,sm.EndTime)) / 60.0
                            ELSE DATEDIFF(MINUTE, sm.StartTime, sm.EndTime) / 60.0
                        END
                    ) AS OTHours
                FROM OverTime ot
                INNER JOIN EmployeeShifts es
                    ON es.EmployeeCode = ot.EmployeeCode
                   AND es.ShiftDate = CAST(ot.FromDate AS DATE)
                INNER JOIN ShiftMasters sm
                    ON sm.ShiftId = es.ShiftId
                WHERE
                    ot.Status = 'Approved'
                    AND MONTH(ot.FromDate) = @Month
                    AND YEAR(ot.FromDate) = @Year
            ),
            OTPivot AS
            (
                SELECT *
                FROM OTBase
                PIVOT
                (
                    SUM(OTHours)
                    FOR DayNo IN (
                        [1],[2],[3],[4],[5],[6],[7],[8],[9],[10],
                        [11],[12],[13],[14],[15],[16],[17],[18],[19],[20],
                        [21],[22],[23],[24],[25],[26],[27],[28],[29],[30],[31]
                    )
                ) p
            )
            SELECT
                e.EmployeeCode,
                CONCAT(e.FirstName,' ',ISNULL(e.LastName,'')) AS EmpName,
                e.Designation,

                -- Total OT
                ISNULL([1],0)+ISNULL([2],0)+ISNULL([3],0)+ISNULL([4],0)+ISNULL([5],0)+
                ISNULL([6],0)+ISNULL([7],0)+ISNULL([8],0)+ISNULL([9],0)+ISNULL([10],0)+
                ISNULL([11],0)+ISNULL([12],0)+ISNULL([13],0)+ISNULL([14],0)+ISNULL([15],0)+
                ISNULL([16],0)+ISNULL([17],0)+ISNULL([18],0)+ISNULL([19],0)+ISNULL([20],0)+
                ISNULL([21],0)+ISNULL([22],0)+ISNULL([23],0)+ISNULL([24],0)+ISNULL([25],0)+
                ISNULL([26],0)+ISNULL([27],0)+ISNULL([28],0)+ISNULL([29],0)+ISNULL([30],0)+
                ISNULL([31],0) AS TotalOvertimeHours,

                -- Day columns
                [1],[2],[3],[4],[5],[6],[7],[8],[9],[10],
                [11],[12],[13],[14],[15],[16],[17],[18],[19],[20],
                [21],[22],[23],[24],[25],[26],[27],[28],[29],[30],[31],

                -- Salary
                MAX(CASE WHEN psd.HeadName = 'Gross' THEN psd.Amount END) AS Gross,
                MAX(CASE WHEN psd.HeadName = 'NetPay' THEN psd.Amount END) AS NetPayableAmount

            FROM OTPivot p
            INNER JOIN Employees e
                ON e.EmployeeCode = p.EmployeeCode
            LEFT JOIN PayrollSalaryDetails psd
                ON psd.EmployeeCode = e.EmployeeCode
               AND psd.Month = @Month
               AND psd.Year  = @Year
            GROUP BY
                e.EmployeeCode, e.FirstName, e.LastName, e.Designation,
                [1],[2],[3],[4],[5],[6],[7],[8],[9],[10],
                [11],[12],[13],[14],[15],[16],[17],[18],[19],[20],
                [21],[22],[23],[24],[25],[26],[27],[28],[29],[30],[31]
            ORDER BY e.EmployeeCode;
            ";

            using SqlCommand cmd = new SqlCommand(query, con);
            cmd.Parameters.AddWithValue("@Month", month);
            cmd.Parameters.AddWithValue("@Year", year);

            con.Open();
            dt.Load(cmd.ExecuteReader());

            return dt;
        }


        private int[] GetYears()
        {
            int currentYear = DateTime.Now.Year;
            return Enumerable.Range(currentYear - 5, 6).Reverse().ToArray();
        }
    }
}
