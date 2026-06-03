
using ClosedXML.Excel;
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Security.Claims;

[Authorize]
public class PayrollReportController : Controller
{
    private readonly HRMSDbContext _db;
    private readonly UserAccessHelper _userAccessHelper;
    private readonly PermissionHelper _permissionHelper;

    public PayrollReportController(
        HRMSDbContext db,
        UserAccessHelper userAccessHelper,
        PermissionHelper permissionHelper)
    {
        _db = db;
        _userAccessHelper = userAccessHelper;
        _permissionHelper = permissionHelper;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? month, int? year, string? department)
    {
        var pageId = await _db.Pages
    .Where(p => p.PageName == "Dept Register")
    .Select(p => p.PageID)
    .FirstOrDefaultAsync();

        if (pageId == Guid.Empty)
            return NotFound("Page not found");

        // Permissions
        var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
        var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
        var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
        var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
        var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
        var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

        // 🚫 No Access
        if (canNoAccess)
            return RedirectToAction("AccessDenied", "Login");

        // ✅ Full Access
        if (canFullAccess)
            canView = canAdd = canEdit = canDelete = true;

        // ❌ If no view permission
        if (!canView)
            return RedirectToAction("AccessDenied", "Login");

        // Pass to UI
        ViewBag.CanView = canView;
        ViewBag.CanAdd = canAdd;
        ViewBag.CanEdit = canEdit;
        ViewBag.CanDelete = canDelete;
        // ================= USER CONTEXT =================
        bool isSuperAdmin = User.IsInRole("Super Admin");
        bool isGlobal = User.FindFirst("IsGlobal")?.Value == "1";

        int? companyId = User.FindFirst("CompanyId") != null
            ? Convert.ToInt32(User.FindFirst("CompanyId")!.Value)
            : null;

        var allowedLocations =
            (!isSuperAdmin && !isGlobal && companyId.HasValue)
                ? await _userAccessHelper.GetAccessibleLocationsAsync(companyId.Value)
                : new List<int>();

        // ================= DEPARTMENT DROPDOWN =================
        List<string> departments;

        if (isSuperAdmin)
        {
            departments = await _db.DepartmentMasters
                .Select(d => d.DepartmentName)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }
        else if (isGlobal && companyId.HasValue)
        {
            departments = await _db.DepartmentMasters
                .Where(d => d.Ref_CompanyId == companyId)
                .Select(d => d.DepartmentName)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }
        else
        {
            departments = await _db.Employees
    .Include(e => e.EmploymentDetails)
        .ThenInclude(ed => ed.Department)
    .Where(e =>
        e.EmploymentDetails != null &&
        e.EmploymentDetails.CompanyId == companyId &&
        allowedLocations.Contains(e.EmploymentDetails.LocationId) &&
        e.EmploymentDetails.Department != null)
    .Select(e => e.EmploymentDetails.Department.DepartmentName)
    .Distinct()
    .OrderBy(x => x)
    .ToListAsync();
        }

        ViewBag.Departments = departments;

        // ================= EMPTY PAGE =================
        if (!month.HasValue || !year.HasValue)
            return View(new List<DeptSalaryRegisterRowVM>());

        // ================= REPORT DATA =================
        var data = await GetReportData(month.Value, year.Value, department);

        return View(data);
    }
    private async Task<List<DeptSalaryRegisterRowVM>> GetReportData(
      int month,
      int year,
      string? department)
    {
        // 🔥 HEADS
        var earningHeads = await _db.PayrollMonthlyDetails_Agro
            .Where(x => x.HeadType == "Earning")
            .Select(x => x.HeadName)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        var deductionHeads = await _db.PayrollMonthlyDetails_Agro
            .Where(x => x.HeadType == "Deduction")
            .Select(x => x.HeadName)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        ViewBag.EarningHeads = earningHeads;
        ViewBag.DeductionHeads = deductionHeads;

        // 🔥 PERFORMANCE FIX (LOAD ONCE)
        var salaryLookup = await _db.EmployeeSalaryBreakups
            .Where(b => b.HeadType == "earning"
                     && b.IsVisible
                     && b.PayrollHeadName.ToUpper() == "GROSS")
            .GroupBy(b => b.EmployeeId)
            .ToDictionaryAsync(g => g.Key, g => g.FirstOrDefault().Amount);

        // 🔥 RAW DATA
        var rawData = await (
            from p in _db.PayrollMonthly_Agro
            join d in _db.PayrollMonthlyDetails_Agro on p.PayrollId equals d.PayrollId
            join e in _db.Employees on p.EmployeeId equals e.Id
            join ed in _db.EmploymentDetails on e.Id equals ed.EmployeeId
            join dept in _db.DepartmentMasters on ed.DepartmentId equals dept.DepartmentId into deptJoin
            from dept in deptJoin.DefaultIfEmpty()
            join dm in _db.DesignationMasters on ed.DesignationId equals dm.DesigId into dmJoin
            from dm in dmJoin.DefaultIfEmpty()

            where p.Month == month
                  && p.Year == year
                  && (string.IsNullOrEmpty(department) || dept.DepartmentName == department)

            select new { p, d, e, dept, dm }
        )
        .AsNoTracking()
        .ToListAsync();

        // 🔥 GROUPING
        var data = rawData
            .GroupBy(x => new
            {
                DepartmentName = x.dept != null ? x.dept.DepartmentName : "UNKNOWN",
                x.e.EmployeeCode,
                x.e.FirstName,
                x.e.LastName,
                DesignationName = x.dm != null ? x.dm.DesignationName : "UNKNOWN",
                x.p.TotalPayDays,
                x.p.TotalEarnings,
                x.p.TotalDeductions,
                x.p.NetPay,
                EmpId = x.e.Id
            })
            .Select(g => new DeptSalaryRegisterRowVM
            {
                Department = g.Key.DepartmentName,
                EmpCode = g.Key.EmployeeCode,
                EmpName = g.Key.FirstName + " " + (g.Key.LastName ?? ""),
                Designation = g.Key.DesignationName,

                EntitledSalary = salaryLookup.ContainsKey(g.Key.EmpId)
                    ? salaryLookup[g.Key.EmpId]
                    : 0,

                PayableDays = g.Key.TotalPayDays,

                Earnings = g
                    .Where(x => x.d.HeadType == "Earning")
                    .GroupBy(x => x.d.HeadName)
                    .ToDictionary(x => x.Key, x => x.Sum(v => v.d.Amount)),

                Deductions = g
                    .Where(x => x.d.HeadType == "Deduction")
                    .GroupBy(x => x.d.HeadName)
                    .ToDictionary(x => x.Key, x => x.Sum(v => v.d.Amount)),

                TotalEarning = g.Key.TotalEarnings,
                TotalDeduction = g.Key.TotalDeductions,
                NetPay = g.Key.NetPay
            })
            .OrderBy(x => x.Department)
            .ThenBy(x => x.EmpCode)
            .ToList();

        return data;
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel(int month, int year, string? department)
    {
        // 🔥 GET DATA
        var data = await GetReportData(month, year, department);

        if (!data.Any())
            return RedirectToAction("Index", new { month, year, department });

        // 🔥 GET DYNAMIC HEADS AGAIN (IMPORTANT)
        var earningHeads = await _db.PayrollMonthlyDetails_Agro
            .Where(x => x.HeadType == "Earning")
            .Select(x => x.HeadName)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        var deductionHeads = await _db.PayrollMonthlyDetails_Agro
            .Where(x => x.HeadType == "Deduction")
            .Select(x => x.HeadName)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Salary Register");

        int row = 1;

        // 🔥 DYNAMIC HEADER
        var headers = new List<string>
    {
        "Emp Code","Name","Designation","Entitled","Pay Days"
    };

        headers.AddRange(earningHeads);
        headers.Add("Total Earn");

        headers.AddRange(deductionHeads);
        headers.Add("Total Ded");
        headers.Add("Net Pay");

        for (int i = 0; i < headers.Count; i++)
            ws.Cell(row, i + 1).Value = headers[i];

        ws.Range(row, 1, row, headers.Count).Style.Font.Bold = true;
        ws.Range(row, 1, row, headers.Count).Style.Fill.BackgroundColor = XLColor.DarkGray;

        row++;

        // 🔥 DATA LOOP
        foreach (var dept in data.GroupBy(x => x.Department))
        {
            ws.Cell(row, 1).Value = dept.Key;
            ws.Range(row, 1, row, headers.Count).Merge();
            ws.Row(row).Style.Font.Bold = true;
            ws.Row(row).Style.Fill.BackgroundColor = XLColor.LightBlue;
            row++;

            foreach (var r in dept)
            {
                int col = 1;

                ws.Cell(row, col++).Value = r.EmpCode;
                ws.Cell(row, col++).Value = r.EmpName;
                ws.Cell(row, col++).Value = r.Designation;
                ws.Cell(row, col++).Value = r.EntitledSalary;
                ws.Cell(row, col++).Value = r.PayableDays;

                // 🔥 Earnings Dynamic
                foreach (var head in earningHeads)
                {
                    ws.Cell(row, col++).Value =
                        r.Earnings.ContainsKey(head) ? r.Earnings[head] : 0;
                }

                ws.Cell(row, col++).Value = r.TotalEarning;

                // 🔥 Deductions Dynamic
                foreach (var head in deductionHeads)
                {
                    ws.Cell(row, col++).Value =
                        r.Deductions.ContainsKey(head) ? r.Deductions[head] : 0;
                }

                ws.Cell(row, col++).Value = r.TotalDeduction;
                ws.Cell(row, col++).Value = r.NetPay;

                row++;
            }

            // 🔥 DEPARTMENT TOTAL
            ws.Cell(row, 1).Value = "Department Total";
            ws.Range(row, 1, row, 5).Merge();

            int colTotal = 6;

            foreach (var head in earningHeads)
            {
                ws.Cell(row, colTotal++).Value =
                    dept.Sum(x => x.Earnings.ContainsKey(head) ? x.Earnings[head] : 0);
            }

            ws.Cell(row, colTotal++).Value = dept.Sum(x => x.TotalEarning);

            foreach (var head in deductionHeads)
            {
                ws.Cell(row, colTotal++).Value =
                    dept.Sum(x => x.Deductions.ContainsKey(head) ? x.Deductions[head] : 0);
            }

            ws.Cell(row, colTotal++).Value = dept.Sum(x => x.TotalDeduction);
            ws.Cell(row, colTotal++).Value = dept.Sum(x => x.NetPay);

            ws.Row(row).Style.Font.Bold = true;
            ws.Row(row).Style.Fill.BackgroundColor = XLColor.LightGoldenrodYellow;

            row += 2;
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        stream.Position = 0;

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SalaryRegister_{month}_{year}.xlsx"
        );
    }

}
