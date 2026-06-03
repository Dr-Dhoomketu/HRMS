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
namespace HRMS2.Controllers
{
    public class DepartmentRegisterController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly UserAccessHelper _userAccessHelper;
        private readonly PermissionHelper _permissionHelper;

        public DepartmentRegisterController(
            HRMSDbContext db,
            UserAccessHelper userAccessHelper, PermissionHelper permissionHelper)
        {
            _db = db;
            _userAccessHelper = userAccessHelper;
            _permissionHelper = permissionHelper;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? month, int? year, string? department)
        {
            var pageId = await _db.Pages
    .Where(p => p.PageName == "Dept Summary")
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
        e.EmploymentDetails.CompanyId == companyId &&
        allowedLocations.Contains(e.EmploymentDetails.LocationId) &&
        e.EmploymentDetails.Department != null)
    .Select(e => e.EmploymentDetails.Department.DepartmentName)
    .Distinct()
    .OrderBy(x => x)
    .ToListAsync();
            }

            ViewBag.Departments = departments;


            if (!month.HasValue || !year.HasValue)
                return View(new List<DeptSummaryRegisterVM>());


            var data = await GetReportData(month.Value, year.Value, department);

            return View(data);
        }

        private async Task<List<DeptSummaryRegisterVM>> GetReportData(
      int month,
      int year,
      string? department)
        {
            // 🔥 GET HEADS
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

            // 🔥 LOAD RAW DATA
            var rawData = await (
                from p in _db.PayrollMonthly_Agro
                join d in _db.PayrollMonthlyDetails_Agro on p.PayrollId equals d.PayrollId
                join e in _db.Employees on p.EmployeeId equals e.Id
                join ed in _db.EmploymentDetails on e.Id equals ed.EmployeeId
                join dept in _db.DepartmentMasters on ed.DepartmentId equals dept.DepartmentId into deptJoin
                from dept in deptJoin.DefaultIfEmpty()

                where p.Month == month
                      && p.Year == year
                      && (string.IsNullOrEmpty(department) || dept.DepartmentName == department)

                select new { p, d, e, dept }
            ).ToListAsync();

            var data = rawData
                .GroupBy(x => new
                {
                    DepartmentName = x.dept != null ? x.dept.DepartmentName : "UNKNOWN"
                })
                .Select(g => new DeptSummaryRegisterVM
                {
                    Department = g.Key.DepartmentName,
                    PaymentMonth = month,
                    PaymentYear = year,

                    EmployeeCount = g.Select(x => x.e.EmployeeCode).Distinct().Count(),

                    Earnings = g
                        .Where(x => x.d.HeadType.ToLower() == "earning")
                        .GroupBy(x => x.d.HeadName)
                        .ToDictionary(x => x.Key, x => x.Sum(v => v.d.Amount)),

                    Deductions = g
                        .Where(x => x.d.HeadType.ToLower() == "deduction")
                        .GroupBy(x => x.d.HeadName)
                        .ToDictionary(x => x.Key, x => x.Sum(v => v.d.Amount)),

                    TotalEarning = g.Sum(x => x.p.TotalEarnings),
                    TotalDeduction = g.Sum(x => x.p.TotalDeductions),
                    NetPay = g.Sum(x => x.p.NetPay)
                })
                .OrderBy(x => x.Department)
                .ToList();

            int i = 1;
            data.ForEach(x => x.SNo = i++);

            return data;
        }
        [HttpGet]
        public async Task<IActionResult> ExportExcel(int month, int year, string? department)
        {
            var data = await GetReportData(month, year, department);

            // 🔥 FETCH HEADS SEPARATELY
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

            if (data == null || !data.Any())
                return RedirectToAction("Index", new { month, year, department });

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Dept Summary");

            int row = 1;

            // 🔥 HEADER (DYNAMIC)
            var headers = new List<string>
    {
        "SNo","Department","Month","Year","Emp Count"
    };

            headers.AddRange(earningHeads);
            headers.Add("Total Earn");
            headers.AddRange(deductionHeads);
            headers.Add("Total Deduction");
            headers.Add("Net Pay");

            for (int i = 0; i < headers.Count; i++)
                ws.Cell(row, i + 1).Value = headers[i];

            ws.Range(row, 1, row, headers.Count).Style.Font.Bold = true;

            row++;

            // 🔥 DATA
            foreach (var r in data)
            {
                int col = 1;

                ws.Cell(row, col++).Value = r.SNo;
                ws.Cell(row, col++).Value = r.Department;
                ws.Cell(row, col++).Value = r.PaymentMonth;
                ws.Cell(row, col++).Value = r.PaymentYear;
                ws.Cell(row, col++).Value = r.EmployeeCount;

                // Earnings
                foreach (var h in earningHeads)
                {
                    ws.Cell(row, col++).Value =
                        r.Earnings.ContainsKey(h) ? r.Earnings[h] : 0;
                }

                ws.Cell(row, col++).Value = r.TotalEarning;

                // Deductions
                foreach (var h in deductionHeads)
                {
                    ws.Cell(row, col++).Value =
                        r.Deductions.ContainsKey(h) ? r.Deductions[h] : 0;
                }

                ws.Cell(row, col++).Value = r.TotalDeduction;
                ws.Cell(row, col++).Value = r.NetPay;

                row++;
            }

            // 🔥 GRAND TOTAL
            ws.Cell(row, 1).Value = "GRAND TOTAL";
            ws.Range(row, 1, row, 5).Merge();

            int colTotal = 6;

            foreach (var h in earningHeads)
            {
                ws.Cell(row, colTotal++).Value =
                    data.Sum(x => x.Earnings.ContainsKey(h) ? x.Earnings[h] : 0);
            }

            ws.Cell(row, colTotal++).Value = data.Sum(x => x.TotalEarning);

            foreach (var h in deductionHeads)
            {
                ws.Cell(row, colTotal++).Value =
                    data.Sum(x => x.Deductions.ContainsKey(h) ? x.Deductions[h] : 0);
            }

            ws.Cell(row, colTotal++).Value = data.Sum(x => x.TotalDeduction);
            ws.Cell(row, colTotal++).Value = data.Sum(x => x.NetPay);

            ws.Row(row).Style.Font.Bold = true;

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            wb.SaveAs(stream);
            stream.Position = 0;

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"DeptSummary_{month}_{year}.xlsx"
            );
        }
    }
}
