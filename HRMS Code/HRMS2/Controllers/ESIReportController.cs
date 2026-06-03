

using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Drawing;
using System.Linq;

public class ESIReportController : Controller
{
    private readonly HRMSDbContext _context;

    public ESIReportController(HRMSDbContext context)
    {
        _context = context;
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

 
    public IActionResult Index(int? year, int? month, string? empCode)
    {
        ViewBag.Years = GetYears();
        ViewBag.Months = GetMonths();
        ViewBag.Employees = GetEmployees();

        var data =
   (
       from pm in _context.PayrollMonthly_Agro
       join d in _context.PayrollMonthlyDetails_Agro
           on pm.PayrollId equals d.PayrollId
       join e in _context.Employees
           on pm.EmployeeId equals e.Id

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

       group d by new
       {
           pm.PayrollId,
           e.EmployeeCode,
           e.FirstName,
           e.LastName,
           pm.TotalPayDays,
           pm.PresentDays,
           pm.LeaveDays,
           pm.HolidayDays,
           pm.WeekOffDays,
           pm.Month,
           pm.Year
       } into g

       select new
       {
           EmpName = g.Key.FirstName + " " + g.Key.LastName,

           //TotalMonthlyWages = g
           //    .Where(x => x.HeadType == "Earning")
           //    .Sum(x => (decimal?)x.Amount) ?? 0,
           TotalMonthlyWages =
    (g.Where(x => x.HeadName == "Gross")
      .Sum(x => (decimal?)x.Amount) ?? 0)
    -
    (g.Where(x => x.HeadName == "Conveyance")
      .Sum(x => (decimal?)x.Amount) ?? 0),
           PayableDays = g.Key.TotalPayDays,

           ReasonCode = 0,

           LastWorkingDay =
               g.Key.TotalPayDays <
               (g.Key.PresentDays
                + g.Key.LeaveDays
                + g.Key.HolidayDays
                + g.Key.WeekOffDays)
               ? new DateTime(g.Key.Year, g.Key.Month, 1)
                   .AddDays((int)g.Key.TotalPayDays - 1)
               : (DateTime?)null,

           ESIEmployee = g
               .Where(x => x.HeadName == "ESIEmployee")
               .Sum(x => (decimal?)x.Amount) ?? 0,

           ESIEmployer = g
               .Where(x => x.HeadName == "ESIEmployer")
               .Sum(x => (decimal?)x.Amount) ?? 0
       }
   )
   .AsEnumerable()
.Where(x => x.TotalMonthlyWages < 21000) 
.Select((x, i) => new
{
    SrNo = i + 1,
       x.EmpName,
       x.TotalMonthlyWages,
       x.PayableDays,
       x.ReasonCode,
       x.LastWorkingDay,
       x.ESIEmployee,
       x.ESIEmployer
   })
   .ToList();
        return View(data);
    }

    // ===============================
    // EXPORT EXCEL
    // ===============================
    public IActionResult ExportExcel(int? year, int? month, string? empCode)
    {
        var data = GetESIData(year, month, empCode);

        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("ESI Report");

        // =========================
        // ✅ COMPANY HEADER
        // =========================
        ws.Cells["A1:G1"].Merge = true;
        ws.Cells["A1"].Value = "SHRI BAJRANG ALLIANCE LTD. (AGRO DIVISION)";
        ws.Cells["A2:G2"].Merge = true;
        ws.Cells["A2"].Value = "Kh No 150, Urla Guma Road, Village Borjhara, RAIPUR";
        ws.Cells["A3:G3"].Merge = true;
        ws.Cells["A3"].Value = "ESIC REPORT";
        ws.Cells["A4:G4"].Merge = true;
        ws.Cells["A4"].Value = $"Month: {month}   Year: {year}";

        using (var range = ws.Cells["A1:G4"])
        {
            range.Style.Font.Bold = true;
            range.Style.Font.Size = 12;
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        }

        // =========================
        // ✅ TABLE HEADER
        // =========================
        string[] headers =
        {
        "Sr No",
        "Employee Name",
        "Total Monthly Wages",
        "No of Days wages paid",
        "Reason Code",
        "Last Working Day"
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

        // =========================
        // ✅ DATA
        // =========================
        int row = headerRow + 1;

        foreach (var x in data)
        {
            ws.Cells[row, 1].Value = x.SrNo;
            ws.Cells[row, 2].Value = x.EmpName;
            ws.Cells[row, 3].Value = x.TotalMonthlyWages;
            ws.Cells[row, 4].Value = x.PayableDays;
            ws.Cells[row, 5].Value = x.ReasonCode;
            ws.Cells[row, 6].Value = x.LastWorkingDay?.ToString("dd-MM-yyyy");

            for (int col = 1; col <= 6; col++)
            {
                var cell = ws.Cells[row, col];
                cell.Style.Border.BorderAround(ExcelBorderStyle.Thin);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            row++;
        }

        // =========================
        // ✅ FORMATTING
        // =========================

        // Currency format
        ws.Column(3).Style.Numberformat.Format = "#,##0";

        // Auto width
        ws.Cells.AutoFitColumns();

        // Freeze header
        ws.View.FreezePanes(headerRow + 1, 1);

        // =========================
        // ✅ RETURN FILE
        // =========================
        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"ESI_Report_{month}_{year}.xlsx"
        );
    }

    // ===============================
    // COMMON DATA
    // ===============================
    private List<dynamic> GetESIData(int? year, int? month, string? empCode)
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
                Name = e.FirstName + " " + e.LastName
            }).ToList();
}
