using Microsoft.AspNetCore.Mvc;
using HRMS2.Data;
using System;
using System.Linq;
using System.Collections.Generic;

namespace HRMS2.Controllers
{
    public class SalaryDisbursementReportController : Controller
    {
        private readonly HRMSDbContext _context;

        public SalaryDisbursementReportController(HRMSDbContext context)
        {
            _context = context;
        }

        // ===============================
        // REPORT VIEW
        // ===============================
        public IActionResult Index(
            int? month,
            int? year,
            int? companyId,
            int? locationId)
        {
            ViewBag.Companies = _context.CompanyMasters
                .OrderBy(x => x.CompanyName)
                .ToList();

            ViewBag.Locations = _context.LocationMasters
                .OrderBy(x => x.LocationName)
                .ToList();

            var data = GetReport(month, year, companyId, locationId);

            ViewBag.Month = month;
            ViewBag.Year = year;

            return View(data);
        }

        // ===============================
        // REPORT DATA (EF CORE)
        // ===============================
        private List<dynamic> GetReport(
            int? month,
            int? year,
            int? companyId,
            int? locationId)
        {
            var query =
                from ps in _context.PayrollSalaryDetails
                join e in _context.Employees
                    on ps.EmployeeId equals e.Id
                join b in _context.EmployeeBankDetails
    on e.EmployeeCode equals b.EmployeeId.ToString() into bankJoin

                from bank in bankJoin.DefaultIfEmpty()

                where (!month.HasValue || ps.Month == month.Value)
                      && (!year.HasValue || ps.Year == year.Value)
                //&& (!companyId.HasValue || e.Ref_CompanyId == companyId.Value)
                //&& (!locationId.HasValue || e.Ref_LocationId == locationId.Value)

                group new { ps, e, bank } by new
                {
                    e.EmployeeCode,
                    e.FirstName,
                    e.MiddleName,
                    e.LastName,
                    BankName = bank != null ? bank.BankName : "-"
                }
                into g

                select new
                {
                    EmployeeID = g.Key.EmployeeCode,

                    EmployeeName =
                        (g.Key.FirstName ?? "") + " " +
                        (g.Key.MiddleName ?? "") + " " +
                        (g.Key.LastName ?? ""),

                    BankName = g.Key.BankName,

                    SalaryAmount = g
                        .Where(x => x.ps.HeadName == "NetPay")
                        .Select(x => (decimal?)x.ps.Amount)
                        .Max(),

                    PaymentDate = g.Max(x => x.ps.PayrollMonthly.CreatedDate),

                    PaymentStatus = g
                        .Where(x => x.ps.HeadName == "NetPay")
                        .Select(x => x.ps.Amount)
                        .Any()
                        ? "Paid"
                        : "Unpaid"
                };

            return query
                .OrderBy(x => x.EmployeeID)
                .ToList<dynamic>();
        }
    }
}



//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Data.SqlClient;
//using Microsoft.Extensions.Configuration;
//using System.Data;

//namespace HRMS2.Controllers
//{
//    public class SalaryDisbursementReportController : Controller
//    {
//        private readonly IConfiguration _configuration;

//        public SalaryDisbursementReportController(IConfiguration configuration)
//        {
//            _configuration = configuration;
//        }

//        // ===============================
//        // REPORT VIEW
//        // ===============================
//        public IActionResult Index(
//            int? month,
//            int? year,
//            int? companyId,
//            int? locationId)
//        {
//            ViewBag.Companies = GetCompanies();
//            ViewBag.Locations = GetLocations();

//            DataTable dt = GetReport(month, year, companyId, locationId);
//            return View(dt);
//        }

//        // ===============================
//        // REPORT DATA
//        // ===============================
//        private DataTable GetReport(
//            int? month,
//            int? year,
//            int? companyId,
//            int? locationId)
//        {
//            DataTable dt = new DataTable();

//            using SqlConnection con = new SqlConnection(
//                _configuration.GetConnectionString("HRMSConnection"));
//            using SqlCommand cmd = new SqlCommand();
//            cmd.Connection = con;
//            cmd.CommandType = CommandType.Text;

//            cmd.CommandText = @"
//SELECT
//    e.EmployeeCode AS [Employee ID],

//    LTRIM(RTRIM(CONCAT(
//        e.FirstName,' ',
//        e.MiddleName,' ',
//        e.LastName
//    ))) AS [Employee Name],

//    ISNULL(b.BankName, '-') AS [Bank Name],

//    MAX(CASE 
//        WHEN ps.HeadName = 'NetPay' 
//        THEN ps.Amount 
//    END) AS [Salary Amount],

//    MAX(ps.CreatedDate) AS [Payment Date],

//    CASE
//        WHEN MAX(CASE 
//                 WHEN ps.HeadName = 'NetPay' 
//                 THEN ps.Amount 
//             END) IS NOT NULL
//        THEN 'Paid'
//        ELSE 'Unpaid'
//    END AS [Payment Status]

//FROM PayrollSalaryDetails ps
//INNER JOIN Employees e
//    ON e.EmployeeCode = ps.EmployeeCode
//INNER JOIN EmploymentDetails ed
//    ON e.Id = ed.EmployeeId
//LEFT JOIN EmployeeBankDetails b
//    ON b.EmployeeId = e.Id

//WHERE
//    (@Month IS NULL OR ps.Month = @Month)
//    AND (@Year IS NULL OR ps.Year = @Year)
//    AND (@CompanyId IS NULL OR ed.CompanyId = @CompanyId)
//    AND (@LocationId IS NULL OR ed.LocationId = @LocationId)
//    AND ed.ResignationDate IS NULL   -- active employees only

//GROUP BY
//    e.EmployeeCode,
//    e.FirstName,
//    e.MiddleName,
//    e.LastName,
//    b.BankName

//ORDER BY e.EmployeeCode;";

//            cmd.Parameters.AddWithValue("@Month", (object?)month ?? DBNull.Value);
//            cmd.Parameters.AddWithValue("@Year", (object?)year ?? DBNull.Value);
//            cmd.Parameters.AddWithValue("@CompanyId", (object?)companyId ?? DBNull.Value);
//            cmd.Parameters.AddWithValue("@LocationId", (object?)locationId ?? DBNull.Value);

//            using SqlDataAdapter da = new SqlDataAdapter(cmd);
//            da.Fill(dt);

//            return dt;
//        }

//        // ===============================
//        // DROPDOWNS
//        // ===============================
//        private DataTable GetCompanies()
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
