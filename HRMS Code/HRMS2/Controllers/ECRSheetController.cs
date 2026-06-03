


using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;

public class ECRSheetController : Controller
{
    private readonly HRMSDbContext _context;

    public ECRSheetController(HRMSDbContext context)
    {
        _context = context;
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }


    //public IActionResult Index(int? month, int? year, string empCode)
    //{
    //    ViewBag.Months = GetMonths();
    //    ViewBag.Years = GetYears();
    //    ViewBag.Employees = GetEmployees();

    //    var rawData =
    //        (from pm in _context.PayrollMonthly_Agro
    //         join d in _context.PayrollMonthlyDetails_Agro
    //            on pm.PayrollId equals d.PayrollId
    //         join e in _context.Employees
    //        on pm.EmployeeId equals e.Id
    //         where
    //            (!month.HasValue || pm.Month == month)
    //            && (!year.HasValue || pm.Year == year)
    //            && (string.IsNullOrEmpty(empCode) || e.EmployeeCode == empCode)
    //&& e.Status == "Active"
    //       && (
    //           e.EmploymentDetails.LastWorkingDate == null
    //           || e.EmploymentDetails.LastWorkingDate.Value.Year > pm.Year
    //           || (
    //               e.EmploymentDetails.LastWorkingDate.Value.Year == pm.Year
    //               && e.EmploymentDetails.LastWorkingDate.Value.Month >= pm.Month
    //           )
    //       )
    //         group new { d, e, pm } by new
    //         {
    //             e.EmployeeCode,

    //             e.FirstName,
    //             e.LastName,
    //             e.DateOfBirth,
    //             pm.AbsentDays
    //         } into g
    //         select new
    //         {

    //             Name = g.Key.FirstName + " " + g.Key.LastName,
    //             DOB = g.Key.DateOfBirth,

    //             GrossPayable = g
    //    .Where(x => x.d.HeadName == "Gross")
    //    .Sum(x => (decimal?)x.d.Amount) ?? 0m,

    //             HRA = g
    //    .Where(x => x.d.HeadName == "HRA")
    //    .Sum(x => (decimal?)x.d.Amount) ?? 0m,
    //             TotalDays = g.Sum(x => x.pm.TotalPayDays),   // OR fixed field
    //             PayableDays = g.Sum(x => x.pm.TotalPayDays), // adjust if needed

    //             NCP_Days = g.Key.AbsentDays
    //         })
    //        .AsEnumerable()
    //        .Select((x, i) =>
    //        {
    //            decimal wageBase = 0;

    //            // ✅ CASE 1: Gross >= 21000 (PF Ceiling Apply)
    //            if (x.GrossPayable >= 21000 && x.TotalDays != 0)
    //            {
    //                if (x.PayableDays == x.TotalDays)
    //                {
    //                    // ✅ Full month → full PF cap
    //                    wageBase = 15000;
    //                }
    //                else
    //                {
    //                    // ✅ Partial month → prorata PF
    //                    wageBase = (15000 / x.TotalDays) * x.PayableDays;
    //                }
    //            }
    //            else
    //            {
    //                // ✅ CASE 2: Below 21000 → actual wage
    //                wageBase = x.GrossPayable - x.HRA;
    //            }

    //            // rounding like SQL
    //            wageBase = Math.Round(wageBase, 0);

    //            // safety
    //            if (wageBase < 0)
    //                wageBase = 0;
    //            return new
    //            {
    //                SrNo = i + 1,
    //                x.Name,

    //                Age = DateTime.Now.Year - x.DOB.Year -
    //       (DateTime.Now.DayOfYear < x.DOB.DayOfYear ? 1 : 0),

    //                GrossPayable = x.GrossPayable,

    //                EPF = wageBase,
    //                EPS = wageBase,
    //                EDLI = wageBase,

    //                EPF_Contribution_Remitted = Math.Round(wageBase * 0.12m, 0),
    //                EPS_Contribution_Remitted = Math.Round(wageBase * 0.0833m, 0),

    //                EPF_EPS_Difference = Math.Round(
    //     (wageBase * 0.12m) - (wageBase * 0.0833m), 0),

    //                NCP_Days = x.NCP_Days,
    //                Refund = 0
    //            };
    //        })
    //        .ToList();

    //    return View(rawData);
    //}
    public IActionResult Index(int? month, int? year, string empCode)
    {
        ViewBag.Months = GetMonths();
        ViewBag.Years = GetYears();
        ViewBag.Employees = GetEmployees();

        // ✅ STEP 1: Dynamic Month Days
        int selectedMonth = month ?? DateTime.Now.Month;
        int selectedYear = year ?? DateTime.Now.Year;

        int monthDays = DateTime.DaysInMonth(selectedYear, selectedMonth);

        var data = (
            from pm in _context.PayrollMonthly_Agro
            join d in _context.PayrollMonthlyDetails_Agro
                on pm.PayrollId equals d.PayrollId
            join e in _context.Employees
                on pm.EmployeeId equals e.Id
            join b in _context.EmployeeBankDetails
on e.Id equals b.EmployeeId into bankGroup
            from b in bankGroup.DefaultIfEmpty()
            where
                (!month.HasValue || pm.Month == month)
                && (!year.HasValue || pm.Year == year)
                && (string.IsNullOrEmpty(empCode) || e.EmployeeCode == empCode)
                && e.Status == "Active"

            group new { d, e, pm } by new
            {
                e.EmployeeCode,
                UANNumber = b != null ? b.UANNumber : "", 
                e.FirstName,
                e.LastName,
                e.DateOfBirth,
                pm.TotalPayDays,
                pm.AbsentDays
            } into g

            select new
            {
                g.Key.EmployeeCode,
                g.Key.UANNumber,
                Name = g.Key.FirstName + " " + g.Key.LastName,
                DOB = g.Key.DateOfBirth,

                PayableDays = g.Key.TotalPayDays,
                MonthDays = monthDays, // ✅ dynamic

                GrossPayable = g
                    .Where(x => x.d.HeadName == "Gross")
                    .Sum(x => (decimal?)x.d.Amount) ?? 0,

                HRA = g
                    .Where(x => x.d.HeadName == "HRA")
                    .Sum(x => (decimal?)x.d.Amount) ?? 0,

                NCP_Days = g.Key.AbsentDays
            }
        )
        .AsEnumerable()
        .Select((x, i) =>
        {
            decimal wageBase = 0;

            // ✅ STEP 2: PF CALCULATION LOGIC
            if (x.GrossPayable >= 21000 && x.MonthDays != 0)
            {
                if (x.PayableDays == x.MonthDays)
                {
                    // Full month
                    wageBase = 15000;
                }
                else
                {
                    // Prorata PF
                    wageBase = (15000 / x.MonthDays) * x.PayableDays;
                }
            }
            else
            {
                // Below 21000
                wageBase = x.GrossPayable - x.HRA;
            }

            // ✅ STEP 3: ROUNDING + SAFETY
            wageBase = Math.Round(wageBase, 0);

            if (wageBase < 0)
                wageBase = 0;

            // ✅ STEP 4: CONTRIBUTIONS
            decimal epf = Math.Round(wageBase * 0.12m, 0);
            decimal eps = Math.Min(Math.Round(wageBase * 0.0833m, 0), 1250);

            return new
            {
                SrNo = i + 1,
                UAN_Number = x.UANNumber,
                x.Name,

                Age = DateTime.Now.Year - x.DOB.Year -
                      (DateTime.Now.DayOfYear < x.DOB.DayOfYear ? 1 : 0),

                GrossPayable = x.GrossPayable,

                EPF = wageBase,
                EPS = wageBase,
                EDLI = wageBase,

                EPF_Contribution_Remitted = epf,
                EPS_Contribution_Remitted = eps,
                EPF_EPS_Difference = epf - eps,

                NCP_Days = x.NCP_Days,
                Refund = 0
            };
        })
        .ToList();

        return View(data);
    }

    public IActionResult ExportExcel(int? month, int? year, string empCode)
    {
        var data = GetECRData(month, year, empCode);

        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("ECR Sheet");

        // ✅ TITLE
        ws.Cells["A1:M1"].Merge = true;
        ws.Cells["A1"].Value = $"ECR Sheet - {month}/{year}";
        ws.Cells["A1"].Style.Font.Size = 16;
        ws.Cells["A1"].Style.Font.Bold = true;
        ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // ✅ HEADERS
        string[] headers =
        {
        "Sr No","UAN Number","Name","Age","Gross Payable",
        "EPF","EPS","EDLI",
        "EPF Contribution","EPS Contribution","EPF-EPS Difference",
        "NCP Days","Refund"
    };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cells[2, i + 1];
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(Color.DarkBlue);
            cell.Style.Font.Color.SetColor(Color.White);
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin);
        }

        // ✅ DATA
        int row = 3;
        foreach (var x in data)
        {
            ws.Cells[row, 1].Value = x.SrNo;
            //ws.Cells[row, 2].Value = x.UAN_Number;
            var uanProp = x.GetType().GetProperty("UAN_Number");
            ws.Cells[row, 2].Value = uanProp != null ? uanProp.GetValue(x, null) : "";
            ws.Cells[row, 3].Value = x.Name;
            ws.Cells[row, 4].Value = x.Age;
            ws.Cells[row, 5].Value = x.GrossPayable;
            ws.Cells[row, 6].Value = x.EPF;
            ws.Cells[row, 7].Value = x.EPS;
            ws.Cells[row, 8].Value = x.EDLI;
            ws.Cells[row, 9].Value = x.EPF_Contribution_Remitted;
            ws.Cells[row, 10].Value = x.EPS_Contribution_Remitted;
            ws.Cells[row, 11].Value = x.EPF_EPS_Difference;
            ws.Cells[row, 12].Value = x.NCP_Days;
            ws.Cells[row, 13].Value = x.Refund;

            // ✅ BORDER + ALIGNMENT
            for (int col = 1; col <= 13; col++)
            {
                ws.Cells[row, col].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                ws.Cells[row, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            row++;
        }

        // ✅ AUTO WIDTH
        ws.Cells.AutoFitColumns();

        return File(
            package.GetAsByteArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"ECR_Sheet_{month}_{year}.xlsx"
        );
    }

    // ======================================================
    // HELPERS
    // ======================================================
    private List<dynamic> GetECRData(int? month, int? year, string empCode)
    {
        return Index(month, year, empCode) is ViewResult vr
            ? ((IEnumerable<dynamic>)vr.Model).ToList()
            : new List<dynamic>();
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
