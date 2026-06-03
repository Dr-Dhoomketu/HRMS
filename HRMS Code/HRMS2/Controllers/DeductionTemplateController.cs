using ClosedXML.Excel;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class DeductionTemplateController : Controller
{
    private readonly HRMSDbContext _db;

    public DeductionTemplateController(HRMSDbContext db)
    {
        _db = db;
    }


    // ================= PAGE LOAD =================
    public async Task<IActionResult> Index(
      int? companyId,
      int? locationId,
      int? month,
      int? year)
    {
        var model = new DeductionTemplatePageViewModel
        {
            CompanyId = companyId ?? 0,
            LocationId = locationId ?? 0,
            Month = month ?? DateTime.Today.Month,
            Year = year ?? DateTime.Today.Year,

            Companies = await _db.CompanyMasters
                .Where(c => c.IsActive)
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName,
                    Selected = c.CompanyId == companyId
                })
                .ToListAsync(),

            Locations = companyId.HasValue
                ? await _db.LocationMasters
                    .Where(l => l.IsActive && l.Ref_CompanyId == companyId)
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName,
                        Selected = l.LocationId == locationId
                    })
                    .ToListAsync()
                : new List<SelectListItem>()
        };

        // 🔥 LOAD UPLOADED DEDUCTIONS
        if (companyId > 0 && locationId > 0)
        {
            model.UploadedDeductions = await (
                from d in _db.PayrollEmployeeDeductions
                join e in _db.Employees on d.EmployeeId equals e.Id
                where d.CompanyId == companyId
                   && d.LocationId == locationId
                   && d.Month == model.Month
                   && d.Year == model.Year
                select new DeductionGridRow
                {
                    EmployeeId = e.Id,
                    EmployeeName = e.GetFullName(),
                    HeadName = d.HeadName,
                    Amount = d.Amount
                }).ToListAsync();
        }

        return View(model);
    }


    [HttpPost]
    public async Task<IActionResult> DownloadTemplate(DeductionTemplatePageViewModel model)
    {
        var heads = await _db.PayrollVariableHeadMasters
            .Where(x => x.CompanyId == model.CompanyId
                     && x.LocationId == model.LocationId
                     && x.IsActive)
            .OrderBy(x => x.HeadName)
            .Select(x => x.HeadName!)
            .ToListAsync();

        var employees = await (
            from e in _db.Employees
            join d in _db.DesignationMasters
                on Convert.ToInt32(e.EmploymentDetails.DesignationId) equals d.DesigId into desg
            from d in desg.DefaultIfEmpty()
            where e.Status == "Active"
               && e.EmploymentDetails.CompanyId == model.CompanyId
               && e.EmploymentDetails.LocationId == model.LocationId
            select new
            {
                e.EmployeeCode,
                EmployeeName = e.GetFullName(),
                Designation = d != null ? d.DesignationName : ""
            }).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Deduction Template");

        int col = 1;
        ws.Cell(1, col++).Value = "EmployeeCode";
        ws.Cell(1, col++).Value = "EmployeeName";
        ws.Cell(1, col++).Value = "Designation";

        foreach (var h in heads)
            ws.Cell(1, col++).Value = h;

        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var emp in employees)
        {
            col = 1;
            ws.Cell(row, col++).Value = emp.EmployeeCode;
            ws.Cell(row, col++).Value = emp.EmployeeName;
            ws.Cell(row, col++).Value = emp.Designation;

            foreach (var _ in heads)
                ws.Cell(row, col++).Value = 0;

            row++;
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        stream.Position = 0;

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Deduction_Template_{model.CompanyId}_{model.LocationId}.xlsx");
    }

    // ================= UPLOAD TEMPLATE =================
    [HttpPost]
    public async Task<IActionResult> UploadDeductionTemplate(DeductionTemplatePageViewModel model)
    {
        if (model.ExcelFile == null || model.ExcelFile.Length == 0)
        {
            TempData["Debug"] = "Please upload Excel file.";
            return RedirectToAction("Index",
                new { model.CompanyId, model.LocationId, model.Month, model.Year });
        }

        using var workbook = new XLWorkbook(model.ExcelFile.OpenReadStream());
        var ws = workbook.Worksheet(1);

        int lastCol = ws.Row(1).LastCellUsed().Address.ColumnNumber;
        int lastRow = ws.LastRowUsed().RowNumber();

        var headNames = new List<string>();
        for (int c = 4; c <= lastCol; c++)
            headNames.Add(ws.Cell(1, c).GetString());

        for (int r = 2; r <= lastRow; r++)
        {
            string empCode = ws.Cell(r, 1).GetString();
            if (string.IsNullOrWhiteSpace(empCode)) continue;

            // 🔥 Convert EmployeeCode to EmployeeId
            var employee = await _db.Employees
                .FirstOrDefaultAsync(e => e.EmployeeCode == empCode);

            if (employee == null) continue;

            int employeeId = employee.Id;

            for (int c = 4; c <= lastCol; c++)
            {
                decimal amount = ws.Cell(r, c).GetValue<decimal>();
                string head = headNames[c - 4];

                var existing = await _db.PayrollEmployeeDeductions.FirstOrDefaultAsync(x =>
                    x.EmployeeId == employeeId &&
                    x.CompanyId == model.CompanyId &&
                    x.LocationId == model.LocationId &&
                    x.HeadName == head &&
                    x.Month == model.Month &&
                    x.Year == model.Year);

                if (existing != null)
                {
                    existing.Amount = amount;
                }
                else
                {
                    _db.PayrollEmployeeDeductions.Add(new PayrollEmployeeDeduction
                    {
                        EmployeeId = employeeId,   // ✅ int
                        CompanyId = model.CompanyId,
                        LocationId = model.LocationId,
                        HeadName = head,
                        Amount = amount,
                        Month = model.Month,
                        Year = model.Year
                    });
                }
            }
        }

        await _db.SaveChangesAsync();

        TempData["Debug"] = "Deduction data saved successfully.";

        // 🔥 KEEP COMPANY & LOCATION
        return RedirectToAction("Index",
            new { model.CompanyId, model.LocationId, model.Month, model.Year });
    }
}
