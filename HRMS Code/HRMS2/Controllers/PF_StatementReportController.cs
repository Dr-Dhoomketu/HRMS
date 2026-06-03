
using DocumentFormat.OpenXml.ExtendedProperties;
using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

public class PF_StatementReportController : Controller
{
    private readonly HRMSDbContext _context;

    public PF_StatementReportController(HRMSDbContext context)
    {
        _context = context;
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }
    public IActionResult Index(int? year, int? month, string empCode)
    {
        ViewBag.Years = GetYears();
        ViewBag.Months = GetMonths();
        ViewBag.Employees = GetEmployees();

        var query =
            from pm in _context.PayrollMonthly_Agro
            join e in _context.Employees
                on pm.EmployeeId equals e.Id

            // ✅ Payroll Details
            join d in _context.PayrollMonthlyDetails_Agro
                on pm.PayrollId equals d.PayrollId

            // ✅ Designation
            join des in _context.DesignationMasters
                on e.EmploymentDetails.DesignationId equals des.DesigId into desGroup
            from des in desGroup.DefaultIfEmpty()

                // ✅ Salary Breakup
            join sb in _context.EmployeeSalaryBreakups
                on e.Id equals sb.EmployeeId into sbGroup
            from sb in sbGroup.DefaultIfEmpty()

                // ✅ Bank Details (PF Number)
            join bd in _context.EmployeeBankDetails
                on e.Id equals bd.EmployeeId into bdGroup
            from bd in bdGroup.DefaultIfEmpty()

            where
                (!year.HasValue || pm.Year == year)
                && (!month.HasValue || pm.Month == month)
                && (string.IsNullOrEmpty(empCode) || e.EmployeeCode == empCode)
                && e.Status == "Active"

            group new { pm, d, e, des, sb, bd } by new
            {
                e.EmployeeCode,
                PFNumber = bd.PFNumber,
                FullName = (e.FirstName ?? "") + " " + (e.MiddleName ?? "") + " " + (e.LastName ?? ""),
                DesignationName = des.DesignationName,
                pm.Year,
                pm.Month
            } into g

            select new
            {
                g.Key.EmployeeCode,
                PF_Number = g.Key.PFNumber,
                Employee_Name = g.Key.FullName,
                g.Key.DesignationName,

                PayableDays = g.Max(x => x.pm.TotalPayDays),
                MonthDays = DateTime.DaysInMonth(g.Key.Year, g.Key.Month),

                // ✅ Earned from Payroll (NO SUM → avoid duplication)
                EarnGross = g.Where(x => x.d.HeadName == "Gross")
                             .Select(x => x.d.Amount)
                             .FirstOrDefault(),

                EarnHRA = g.Where(x => x.d.HeadName == "HRA")
                           .Select(x => x.d.Amount)
                           .FirstOrDefault(),

                // ✅ Master values
                MasterGross = g.Where(x => x.sb != null && x.sb.PayrollHeadName == "Gross")
                               .Select(x => (decimal?)x.sb.Amount)
                               .FirstOrDefault() ?? 0,

                MasterHRA = g.Where(x => x.sb != null && x.sb.PayrollHeadName == "HRA")
                             .Select(x => (decimal?)x.sb.Amount)
                             .FirstOrDefault() ?? 0
            };

        var list = query.AsEnumerable().Select((x, i) =>
        {
            decimal pfWages = 0;
            decimal pfPayableWages = 0;

            // ✅ PF LOGIC
            if (x.EarnGross >= 21000)
            {
                pfWages = 15000;

                pfPayableWages = (x.PayableDays == x.MonthDays)
                    ? 15000
                    : (15000 / x.MonthDays) * x.PayableDays;
            }
            else
            {
                pfWages = x.MasterGross - x.MasterHRA;
                pfPayableWages = x.EarnGross - x.EarnHRA;
            }

            pfWages = Math.Round(pfWages, 0);
            pfPayableWages = Math.Round(pfPayableWages, 0);

            if (pfWages < 0) pfWages = 0;
            if (pfPayableWages < 0) pfPayableWages = 0;

            decimal employee = Math.Round(pfPayableWages * 0.12m, 0);
            decimal employer = Math.Round(pfPayableWages * 0.12m, 0);

            return new
            {
                SrNo = (int?)(i + 1),
                x.EmployeeCode,
                x.PF_Number,
                x.Employee_Name,
                x.DesignationName,

                PayableDays = (decimal)x.PayableDays,
                NCP_Days = (decimal)(x.MonthDays - x.PayableDays),

                Gross_Salary = Math.Round(x.MasterGross, 0),
                Earn_Gross = Math.Round(x.EarnGross, 0),

                PF_Wages = pfWages,
                PF_Payable_Wages = pfPayableWages,

                EMPLOYEE = employee,
                EMPLOYER = employer
            };
        }).ToList();

        // ✅ TOTAL ROW
        list.Add(new
        {
            SrNo = (int?)null,
            EmployeeCode = "",
            PF_Number = "",
            Employee_Name = "Total Amount",
            DesignationName = "",
            PayableDays = 0m,
            NCP_Days = 0m,
            Gross_Salary = list.Sum(x => x.Gross_Salary),
            Earn_Gross = list.Sum(x => x.Earn_Gross),
            PF_Wages = list.Sum(x => x.PF_Wages),
            PF_Payable_Wages = list.Sum(x => x.PF_Payable_Wages),
            EMPLOYEE = list.Sum(x => x.EMPLOYEE),
            EMPLOYER = list.Sum(x => x.EMPLOYER)
        });

        return View(list);
    }
   

    public IActionResult ExportExcel(int? year, int? month, string empCode)
    {
        var data = Index(year, month, empCode) is ViewResult vr
            ? ((IEnumerable<dynamic>)vr.Model).ToList()
            : new List<dynamic>();
        var company = _context.CompanyMasters.FirstOrDefault(c => c.CompanyId == 23);
        var location = _context.LocationMasters.FirstOrDefault(l => l.LocationId == 32);
        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("PF Statement");

        // ===== HEADER =====
        ws.Cells["A1:L1"].Merge = true;
        ws.Cells["A1"].Value = company != null ? company.CompanyName : "Company Name";

        ws.Cells["A2:L2"].Merge = true;
        ws.Cells["A2"].Value = location != null ? location.LocationName : "Location";
        ws.Cells["A3:N3"].Merge = true;
        ws.Cells["A3"].Value = "PF STATEMENT";
        ws.Cells["A4:N4"].Merge = true;
        ws.Cells["A4"].Value = $"Month: {month}  Year: {year}";

        ws.Cells["A1:A4"].Style.Font.Bold = true;
        ws.Cells["A1:A4"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // ===== HEADERS =====
        string[] headers =
   {
    "Sr.No","Emp Code","PF Number","Employee Name","Designation",
    "Payable Days","NCP Days","Gross Salary","Earn Gross",
    "PF Wages","PF Payable Wages","EMPLOYEE","EMPLOYER"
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

        // ===== DATA =====
        int row = headerRow + 1;

        foreach (var x in data)
        {
            ws.Cells[row, 1].Value = x.SrNo;
            ws.Cells[row, 2].Value = x.EmployeeCode;
            ws.Cells[row, 3].Value = x.PF_Number;
            ws.Cells[row, 4].Value = x.Employee_Name;
            ws.Cells[row, 4].Value = x.DesignationName;
            ws.Cells[row, 5].Value = x.PayableDays;
            ws.Cells[row, 6].Value = x.NCP_Days;
            ws.Cells[row, 7].Value = x.Gross_Salary;
            ws.Cells[row, 8].Value = x.Earn_Gross;
            ws.Cells[row, 9].Value = x.PF_Wages;
            ws.Cells[row, 10].Value = x.PF_Payable_Wages;
            ws.Cells[row, 11].Value = x.EMPLOYEE;
            ws.Cells[row, 12].Value = x.EMPLOYER;

            for (int col = 1; col <= 12; col++)
            {
                var cell = ws.Cells[row, col];
                cell.Style.Border.BorderAround(ExcelBorderStyle.Thin);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            // Highlight total row
            if (x.Employee_Name == "Total Amount")
            {
                var totalRange = ws.Cells[row, 1, row, 12];

                totalRange.Style.Font.Bold = true;

                // ✅ VERY IMPORTANT LINE
                totalRange.Style.Fill.PatternType = ExcelFillStyle.Solid;

                totalRange.Style.Fill.BackgroundColor.SetColor(Color.LightYellow);
            }

            row++;
        }

        ws.Cells.AutoFitColumns();
        ws.View.FreezePanes(headerRow + 1, 1);

        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"PF_Statement_{month}_{year}.xlsx"
        );
    }
    // =========================================
    // DROPDOWNS
    // =========================================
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
