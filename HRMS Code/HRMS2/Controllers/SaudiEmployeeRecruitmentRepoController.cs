//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Data.SqlClient;
//using Microsoft.Extensions.Configuration;
//using OfficeOpenXml;
//using OfficeOpenXml.Style;
//using System.Data;
//using System.Drawing;

//public class SaudiEmployeeRecruitmentRepoController : Controller
//{
//    private readonly IConfiguration _configuration;

//    public SaudiEmployeeRecruitmentRepoController(IConfiguration configuration)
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
//        {
//            using (SqlCommand cmd = new SqlCommand())
//            {
//                cmd.Connection = con;
//                cmd.CommandType = CommandType.Text;

//                cmd.CommandText = @"
//       SELECT
//    e.EmployeeCode AS EmployeeID,
//    LTRIM(RTRIM(
//        CONCAT(
//            e.FirstName, ' ',
//            ISNULL(e.MiddleName, ''), ' ',
//            e.LastName
//        )
//    )) AS EmployeeName,
//    e.Nationality,
//    dm.DesignationName AS Designation,
//    d.DepartmentName AS Department,
//    ed.DateOfJoining,
//    ld.DETAIL_NAME AS EmploymentType,
//    CASE 
//        WHEN ed.ResignationDate IS NULL THEN 'Active'
//        ELSE 'Inactive'
//    END AS Status
//FROM Employees e
//LEFT JOIN EmploymentDetails ed
//    ON e.Id = ed.EmployeeId
//LEFT JOIN DepartmentMasters d
//    ON ed.DepartmentId = d.DepartmentID
//LEFT JOIN DesignationMasters dm
//    ON ed.DesignationId = dm.DesigId
//LEFT JOIN LookupDetail ld
//    ON ed.EmploymentType = ld.DETAIL_NAME
//LEFT JOIN LookupTable lt
//    ON lt.Id = ld.REF_LOOKUP_ID
//   AND lt.LOOKUP_NAME = 'Employment Type'
//WHERE
//    (@CompanyId IS NULL OR ed.CompanyId = @CompanyId)
//    AND (@LocationId IS NULL OR ed.LocationId = @LocationId)
//    AND ed.EmploymentType = 'Permanent'
//ORDER BY EmployeeName;


//";

//                cmd.Parameters.AddWithValue("@CompanyId",
//                    company.HasValue ? company.Value : (object)DBNull.Value);

//                cmd.Parameters.AddWithValue("@LocationId",
//                    location.HasValue ? location.Value : (object)DBNull.Value);

//                SqlDataAdapter da = new SqlDataAdapter(cmd);
//                da.Fill(dt);
//            }
//        }

//        // Dropdowns
//        ViewBag.Companies = GetCompanyList();
//        ViewBag.Locations = GetLocationList();
//        ViewBag.Departments = GetDepartmentList();
//        return View(dt);
//    }

//    // ======================================
//    // COMPANY DROPDOWN
//    // ======================================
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

//    // ======================================
//    // LOCATION DROPDOWN
//    // ======================================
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

//    private DataTable GetDepartmentList()
//    {
//        DataTable dt = new DataTable();

//        using (SqlConnection con = new SqlConnection(
//            _configuration.GetConnectionString("HRMSConnection")))
//        {
//            using (SqlDataAdapter da = new SqlDataAdapter(
//                "SELECT DepartmentID, DepartmentName FROM DepartmentMasters", con))
//            {
//                da.Fill(dt);
//            }
//        }
//        return dt;
//    }



//    // ======================================
//    // EXPORT TO EXCEL
//    // ======================================
//    public IActionResult ExportSaudiEmployeeRecruitmentReport(int? company, int? location)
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
//                 SELECT
//    e.EmployeeCode AS EmployeeID,
//    LTRIM(RTRIM(CONCAT(e.FirstName,' ',e.MiddleName,' ',e.LastName))) AS EmployeeName,
//    e.Nationality,
//    dm.DesignationName AS Designation,
//    d.DepartmentName AS Department,
//    e.DOJ,
//    ld.DETAIL_NAME AS EmploymentType,
//    CASE WHEN e.Active = 0 THEN 'Active' ELSE 'Inactive' END AS Status
//FROM Employees e
//LEFT JOIN DepartmentMasters d ON e.Department = d.DepartmentID
//LEFT JOIN DesignationMasters dm ON e.Designation = dm.DesigId
//LEFT JOIN LookupDetail ld ON e.EmploymentType = ld.Id
//LEFT JOIN LookupTable lt ON lt.Id = ld.REF_LOOKUP_ID
//    AND lt.LOOKUP_NAME = 'Employment Type'
//WHERE
//    (@CompanyId IS NULL OR e.Ref_CompanyId = @CompanyId)
//    AND (@LocationId IS NULL OR e.Ref_LocationId = @LocationId)
//ORDER BY EmployeeName";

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
//            var ws = package.Workbook.Worksheets.Add("Saudi Employee Recruitment");

//            string[] headers =
//            {
//                "Employee ID",
//                "Employee Name",
//                "Nationality",
//                "Job Title",
//                "Department",
//                "Joining Date",
//                "Employment Type",
//                "Offer Reference",
//                "Status"
//            };

//            // Headers
//            for (int i = 0; i < headers.Length; i++)
//            {
//                ws.Cells[1, i + 1].Value = headers[i];
//            }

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
//                ws.Cells[row, 4].Value = dr["Designation"];
//                ws.Cells[row, 5].Value = dr["Department"];
//                ws.Cells[row, 6].Value = dr["DOJ"];
//                ws.Cells[row, 7].Value = dr["EmploymentType"];
//                ws.Cells[row, 8].Value = dr["Status"];

//                ws.Cells[row, 6].Style.Numberformat.Format = "dd-MMM-yyyy";


//                ws.Cells[row, 6].Style.Numberformat.Format = "dd-MMM-yyyy";

//                if (dr["Status"].ToString() == "Active")
//                    ws.Cells[row, 9].Style.Font.Color.SetColor(Color.Green);
//                else
//                    ws.Cells[row, 9].Style.Font.Color.SetColor(Color.Red);

//                row++;
//            }

//            ws.Cells.AutoFitColumns();

//            return File(
//                package.GetAsByteArray(),
//                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
//                "Saudi_Employee_Recruitment_Report.xlsx"
//            );
//        }
//    }

//}


using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using System.Linq;

public class SaudiEmployeeRecruitmentRepoController : Controller
{
    private readonly HRMSDbContext _context;

    public SaudiEmployeeRecruitmentRepoController(HRMSDbContext context)
    {
        _context = context;
    }

    // ================================
    // INDEX
    // ================================
    public IActionResult Index(int? company, int? location)
    {
        var data = GetData(company, location);

        ViewBag.Companies = GetCompanyList();
        ViewBag.Locations = GetLocationList();
        ViewBag.Departments = GetDepartmentList();

        return View(data);
    }

    // ================================
    // EXPORT
    // ================================
    public IActionResult ExportSaudiEmployeeRecruitmentReport(int? company, int? location)
    {
        var data = GetData(company, location);

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("Saudi Employee Recruitment");

        string[] headers =
        {
            "Employee ID",
            "Employee Name",
            "Nationality",
            "Job Title",
            "Department",
            "Joining Date",
            "Employment Type",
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
        foreach (var x in data)
        {
            ws.Cells[row, 1].Value = x.EmployeeID;
            ws.Cells[row, 2].Value = x.EmployeeName;
            ws.Cells[row, 3].Value = x.Nationality;
            ws.Cells[row, 4].Value = x.Designation;
            ws.Cells[row, 5].Value = x.Department;
            ws.Cells[row, 6].Value = x.DOJ;
            ws.Cells[row, 7].Value = x.EmploymentType;
            ws.Cells[row, 8].Value = x.Status;

            ws.Cells[row, 6].Style.Numberformat.Format = "dd-MMM-yyyy";
            ws.Cells[row, 8].Style.Font.Color.SetColor(
                x.Status == "Active" ? Color.Green : Color.Red);

            row++;
        }

        ws.Cells.AutoFitColumns();

        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Saudi_Employee_Recruitment_Report.xlsx");
    }

    // ================================
    // CORE QUERY (NO JOINS)
    // ================================
    private List<dynamic> GetData(int? company, int? location)
    {
        var query =
            from e in _context.Employees
            join ed in _context.EmploymentDetails
                on e.Id equals ed.EmployeeId

            where (!company.HasValue || ed.CompanyId == company.Value)
               && (!location.HasValue || ed.LocationId == location.Value)

            select new
            {
                EmployeeID = e.EmployeeCode,

                EmployeeName =
                    (e.FirstName ?? "") + " " +
                    (e.MiddleName ?? "") + " " +
                    (e.LastName ?? ""),

                e.Nationality,

                Designation =
                    _context.DesignationMasters
                        .Where(d => d.DesigId == ed.DesignationId)
                        .Select(d => d.DesignationName)
                        .FirstOrDefault(),

                Department =
                    _context.DepartmentMasters
                        .Where(d => d.DepartmentId == ed.DepartmentId)
                        .Select(d => d.DepartmentName)
                        .FirstOrDefault(),

                DOJ = ed.DateOfJoining,

                EmploymentType =
                    _context.LookupDetails
                        .Where(l => l.DetailName == ed.EmploymentType)
                        .Select(l => l.DetailName)
                        .FirstOrDefault(),

                Status = e.Status == "Active" ? "Active" : "Inactive"
            };

        return query
            .OrderBy(x => x.EmployeeName)
            .ToList<dynamic>();
    }

    // ================================
    // DROPDOWNS
    // ================================
    private object GetCompanyList() =>
        _context.CompanyMasters
            .Select(x => new { x.CompanyId, x.CompanyName })
            .ToList();

    private object GetLocationList() =>
        _context.LocationMasters
            .Select(x => new { x.LocationId, x.LocationName })
            .ToList();

    private object GetDepartmentList() =>
        _context.DepartmentMasters
            .Select(x => new { x.DepartmentId, x.DepartmentName })
            .ToList();
}
