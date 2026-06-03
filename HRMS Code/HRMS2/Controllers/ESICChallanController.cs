


using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Drawing;
using System.Linq;

public class ESICChallanController : Controller
{
    private readonly HRMSDbContext _context;

    public ESICChallanController(HRMSDbContext context)
    {
        _context = context;
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    // ===============================
    // INDEX
    // ===============================
    public IActionResult Index(int? year, int? month, string empCode)
    {
        ViewBag.Years = GetYears();
        ViewBag.Months = GetMonths();
        ViewBag.Employees = GetEmployees();

        var rawData =
        (
            from pm in _context.PayrollMonthly_Agro

            join d in _context.PayrollMonthlyDetails_Agro
                on pm.PayrollId equals d.PayrollId

            join e in _context.Employees
                on pm.EmployeeId equals e.Id

            // ================= BANK DETAILS JOIN =================
            join eb in _context.EmployeeBankDetails
                on e.Id equals eb.EmployeeId into ebGroup
            from eb in ebGroup.DefaultIfEmpty()

                // ================= SALARY BREAKUP JOIN =================
            join sb in _context.EmployeeSalaryBreakups
                on e.Id equals sb.EmployeeId into sbGroup
            from sb in sbGroup.DefaultIfEmpty()

            where
                (!year.HasValue || pm.Year == year)
                && (!month.HasValue || pm.Month == month)
                && (string.IsNullOrEmpty(empCode) || e.EmployeeCode == empCode)
                && e.Status == "Active"
                && (
                    e.EmploymentDetails.LastWorkingDate == null
                    || e.EmploymentDetails.LastWorkingDate.Value.Year > pm.Year
                    || (
                        e.EmploymentDetails.LastWorkingDate.Value.Year == pm.Year
                        && e.EmploymentDetails.LastWorkingDate.Value.Month >= pm.Month
                    )
                )

            // ================= GROUP =================
            group new { d, sb, eb } by new
            {
                e.EmployeeCode,
                e.FirstName,
                e.LastName,

                // ================= ESI NUMBER =================
                ESINo = eb != null ? eb.ESICNumber : ""
            } into g

            select new
            {
                EmpCode = g.Key.EmployeeCode,

                // ================= PASS ESI NUMBER =================
                ESINo = g.Key.ESINo,

                EmployeeName = g.Key.FirstName + " " + g.Key.LastName,

                Gross = g.Where(x => x.d.HeadName == "Gross")
                    .Sum(x => (decimal?)x.d.Amount) ?? 0,

                Conveyance = g.Where(x => x.d.HeadName == "Conveyance")
                    .Sum(x => (decimal?)x.d.Amount) ?? 0,

                ESIEmployer = g.Where(x => x.d.HeadName == "ESIEmployer")
                    .Sum(x => (decimal?)x.d.Amount) ?? 0,

                BreakupGross = g
                    .Where(x => x.sb != null && x.sb.PayrollHeadName == "Gross")
                    .Select(x => (decimal?)x.sb.Amount)
                    .FirstOrDefault() ?? 0
            }
        )
        .AsEnumerable()
        .Select(x =>
        {
            decimal wages = x.Gross - x.Conveyance;

            return new
            {
                x.EmpCode,

                // ================= PASS AGAIN =================
                x.ESINo,

                x.EmployeeName,

                Wages = wages,

                ESIEmployee = Math.Ceiling(wages * 0.0075m),

                x.ESIEmployer,

                x.BreakupGross
            };
        })
        .Where(x => x.Wages < 21000)
        .Select((x, i) => new
        {
            SrNo = i + 1,

            // ================= FINAL PASS =================
            x.ESINo,

            x.EmpCode,
            x.EmployeeName,
            x.Wages,
            x.ESIEmployee,
            x.ESIEmployer,
            x.BreakupGross
        })
        .ToList();

        // ================= TOTAL ROW =================
        var total = new
        {
            SrNo = 0,
            ESINo = "",
            EmpCode = "",
            EmployeeName = "TOTAL",

            Wages = rawData.Sum(x => x.Wages),

            ESIEmployee = rawData.Sum(x => x.ESIEmployee),

            ESIEmployer = rawData.Sum(x => x.ESIEmployer),

            BreakupGross = rawData.Sum(x => x.BreakupGross)
        };

        rawData.Add(total);

        return View(rawData);
    }
    //    public IActionResult Index(int? year, int? month, string empCode)
    //    {
    //        ViewBag.Years = GetYears();
    //        ViewBag.Months = GetMonths();
    //        ViewBag.Employees = GetEmployees();

    //        var rawData =
    //        (
    //            from pm in _context.PayrollMonthly_Agro
    //            join d in _context.PayrollMonthlyDetails_Agro
    //                on pm.PayrollId equals d.PayrollId
    //            join e in _context.Employees

    //                on pm.EmployeeId equals e.Id
    //            join eb in _context.EmployeeBankDetails
    //       on e.Id equals eb.EmployeeId into ebGroup
    //            from eb in ebGroup.DefaultIfEmpty()


    //            join sb in _context.EmployeeSalaryBreakups
    //on e.Id equals sb.EmployeeId into sbGroup
    //            from sb in sbGroup.DefaultIfEmpty()
    //            where
    //                (!year.HasValue || pm.Year == year)
    //                && (!month.HasValue || pm.Month == month)
    //                && (string.IsNullOrEmpty(empCode) || e.EmployeeCode == empCode)
    //                && e.Status == "Active"
    //                && (
    //                    e.EmploymentDetails.LastWorkingDate == null
    //                    || e.EmploymentDetails.LastWorkingDate.Value.Year > pm.Year
    //                    || (
    //                        e.EmploymentDetails.LastWorkingDate.Value.Year == pm.Year
    //                        && e.EmploymentDetails.LastWorkingDate.Value.Month >= pm.Month
    //                    )
    //                )

    //            group new { d, sb, eb } by new
    //            {
    //                e.EmployeeCode,
    //                e.FirstName,
    //                e.LastName,

    //                // ================= ESI NUMBER =================
    //                ESINo = eb != null ? eb.ESICNumber : ""
    //            } into g


    //            select new
    //            {
    //                EmpCode = g.Key.EmployeeCode,
    //                EmployeeName = g.Key.FirstName + " " + g.Key.LastName,

    //                Gross = g.Where(x => x.d.HeadName == "Gross")
    //               .Sum(x => (decimal?)x.d.Amount) ?? 0,

    //                Conveyance = g.Where(x => x.d.HeadName == "Conveyance")
    //                    .Sum(x => (decimal?)x.d.Amount) ?? 0,

    //                ESIEmployer = g.Where(x => x.d.HeadName == "ESIEmployer")
    //                     .Sum(x => (decimal?)x.d.Amount) ?? 0,

    //                // ✅ NOW WORKS
    //                BreakupGross = g.Where(x => x.sb != null && x.sb.PayrollHeadName == "Gross")
    //                      .Select(x => (decimal?)x.sb.Amount)
    //                      .FirstOrDefault() ?? 0
    //            }
    //        )
    //        .AsEnumerable()
    //        .Select(x =>
    //        {
    //            decimal wages = x.Gross - x.Conveyance;

    //            return new
    //            {
    //                x.EmpCode,
    //                x.EmployeeName,
    //                Wages = wages,
    //                ESIEmployee = Math.Ceiling(wages * 0.0075m),
    //                x.ESIEmployer,
    //                x.BreakupGross
    //            };
    //        })
    //        .Where(x => x.Wages < 21000) // ✅ FILTER
    //        .Select((x, i) => new
    //        {
    //            SrNo = i + 1,
    //            x.EmpCode,
    //            x.EmployeeName,
    //            x.Wages,
    //            x.ESIEmployee,
    //            x.ESIEmployer,
    //            x.BreakupGross
    //        })
    //        .ToList();

    //        // ✅ TOTAL ROW
    //        var total = new
    //        {
    //            SrNo = 0,
    //            EmpCode = "",
    //            EmployeeName = "TOTAL",
    //            Wages = rawData.Sum(x => x.Wages),
    //            ESIEmployee = rawData.Sum(x => x.ESIEmployee),
    //            ESIEmployer = rawData.Sum(x => x.ESIEmployer),
    //            BreakupGross = rawData.Sum(x => x.BreakupGross)
    //        };

    //        rawData.Add(total);

    //        return View(rawData);
    //    }

    // ===============================
    // EXPORT EXCEL
    // ===============================
    public IActionResult ExportExcel(int? year, int? month, string empCode)
    {
        var data = Index(year, month, empCode) is ViewResult vr
            ? ((System.Collections.IEnumerable)vr.Model).Cast<dynamic>().ToList()
            : new();
        var company = _context.CompanyMasters.FirstOrDefault(c => c.CompanyId == 23);
        var location = _context.LocationMasters.FirstOrDefault(l => l.LocationId == 32);
        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("ESIC Challan");

        // ================= HEADER =================
        ws.Cells["A1:L1"].Merge = true;
        ws.Cells["A1"].Value = company != null ? company.CompanyName : "Company Name";

        ws.Cells["A2:L2"].Merge = true;
        ws.Cells["A2"].Value = location != null ? location.LocationName : "Location";
        ws.Cells["A3:H3"].Merge = true;
        ws.Cells["A3"].Value = "ESIC CHALLAN";
        ws.Cells["A4:H4"].Merge = true;
        ws.Cells["A4"].Value = $"Month: {month}   Year: {year}";

        ws.Cells["A1:A4"].Style.Font.Bold = true;
        ws.Cells["A1:A4"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // ================= TABLE HEADER =================
        string[] headers =
        {
        "Sr No", "ESI No", "Emp Code", "Employee Name",
        "Wages", "ESI Employee", "ESI Employer", "Entitled Salary"
    };

        int headerRow = 6;

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cells[headerRow, i + 1];
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(Color.DarkBlue);
            cell.Style.Font.Color.SetColor(Color.White);
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin);
        }

        // ================= DATA =================
        int row = headerRow + 1;

        foreach (var x in data)
        {
            ws.Cells[row, 1].Value = x.SrNo == 0 ? "" : x.SrNo;
            ws.Cells[row, 2].Value = ""; // ESI No
            ws.Cells[row, 3].Value = x.EmpCode;
            ws.Cells[row, 4].Value = x.EmployeeName;
            ws.Cells[row, 5].Value = x.Wages;
            ws.Cells[row, 6].Value = x.ESIEmployee;
            ws.Cells[row, 7].Value = x.ESIEmployer;
            ws.Cells[row, 8].Value = x.BreakupGross;

            for (int col = 1; col <= 8; col++)
            {
                var cell = ws.Cells[row, col];
                cell.Style.Border.BorderAround(ExcelBorderStyle.Thin);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            // ✅ TOTAL ROW STYLE
            if (x.SrNo == 0)
            {
                var range = ws.Cells[row, 1, row, 8];

                range.Style.Font.Bold = true;

                // ✅ REQUIRED LINE (fix)
                range.Style.Fill.PatternType = ExcelFillStyle.Solid;

                range.Style.Fill.BackgroundColor.SetColor(Color.LightYellow);
            }

            row++;
        }

        // FORMAT
        ws.Column(5).Style.Numberformat.Format = "#,##0";
        ws.Column(6).Style.Numberformat.Format = "#,##0";
        ws.Column(7).Style.Numberformat.Format = "#,##0";

        ws.Cells.AutoFitColumns();
        ws.View.FreezePanes(headerRow + 1, 1);

        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "ESIC_Challan.xlsx"
        );
    }

    // ===============================
    // COMMON DATA
    // ===============================
    private List<dynamic> GetESICData(int? year, int? month, string empCode)
    {
        return Index(year, month, empCode) is ViewResult vr
            ? ((System.Collections.IEnumerable)vr.Model).Cast<dynamic>().ToList()
            : new();
    }

    private object GetYears()
        => Enumerable.Range(2020, DateTime.Now.Year - 2019)
            .Reverse()
            .Select(y => new { Year = y })
            .ToList();

    private object GetMonths()
        => Enumerable.Range(1, 12)
            .Select(i => new
            {
                MonthNo = i,
                MonthName = System.Globalization.CultureInfo
                    .CurrentCulture.DateTimeFormat.GetMonthName(i)
            }).ToList();

    private object GetEmployees()
        => _context.Employees
            .Select(e => new
            {
                e.EmployeeCode,
                Name = "(" + e.EmployeeCode + ") " + e.FirstName + " " + e.LastName
            }).ToList();
}
