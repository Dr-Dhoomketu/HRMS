using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OfficeOpenXml;

namespace HRMS2.Controllers.Payroll
{
    [Authorize]
    public class PayrollBreakupController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly PermissionHelper _permissionHelper;
        private readonly IFormulaEvaluator _evaluator;
        private readonly IDropdownService _dropdownService;
        private readonly IMemoryCache _cache;
        public PayrollBreakupController(HRMSDbContext db, PermissionHelper permissionHelper, IFormulaEvaluator evaluator, IDropdownService dropdownService, IMemoryCache cache)
        {
            _db = db;
            _permissionHelper = permissionHelper;
            _evaluator = evaluator;
            _dropdownService = dropdownService;
            _cache = cache;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Companies = await _dropdownService.GetCompanySelectList();
            return View();
        }

        public async Task<IActionResult> SalaryBreakup()
        {
            ViewBag.Companies = await _dropdownService.GetCompanySelectList();
            return View();
        }

        public IActionResult Details(int? Id)
        {
            if (Id == null || Id == 0)
            {
                return NotFound();
            }
            var empData = _db.Employees.Where(e => e.Id == Id).Select(x => new
            {
                id = x.Id,
                empCode = x.EmployeeCode,
                empName = x.GetFullName(),
                dept = x.EmploymentDetails.Department.DepartmentName,
                desg = x.EmploymentDetails.Designation.DesignationName,
                companyId = x.EmploymentDetails.CompanyId,
                companyName = x.EmploymentDetails.Company.CompanyName,
                locationId = x.EmploymentDetails.LocationId,
                locationName = x.EmploymentDetails.Location.LocationName,
                salaryCategoryId = x.EmploymentDetails.SalaryCategoryId
            }).FirstOrDefault();

            if (empData == null) return NotFound();
            var heads = _db.PayrollHeadMasters
                    .Where(h =>
                        h.CompanyId == empData.companyId &&
                        h.LocationId == empData.locationId &&
                        h.IsActive &&
                        h.CategoryBinds.Any(b => b.CategoryId == empData.salaryCategoryId)
                    )
                    .ToList();

            var order = _evaluator.GetEvaluationOrder(heads);
            var orderMap = order.Select((name, index) => new { name, index }).ToDictionary(x => x.name, x => x.index);

            var data = _db.EmployeeSalaryBreakups
                .Where(b => b.EmployeeId == Id && b.BreakupToDate == null)
                .AsEnumerable() // switch to in-memory for custom ordering
                .GroupBy(x => x.HeadType)
                .ToDictionary(
                    g => g.Key,
                    g => g
                        .OrderBy(x => orderMap.ContainsKey(x.Name) ? orderMap[x.Name] : int.MaxValue)
                        .ToList()
                );


            var result = Json(new { employeeDetails = empData, breakup = data });
            ViewBag.EmployeeBreakup = result;
            return View("SalaryBreakup");
        }

        #region Api Calls
        private async Task<Dictionary<string, List<EmployeeSalaryBreakup>>> CalculateBreakup(Employee emp, decimal grossValue)
        {
            var data = _evaluator.Calculate(emp, grossValue);
            return data;
        }
        public async Task<IActionResult> GenerateBreakup(int employeeId, decimal grossValue)
        {
            try
            {

                Employee? emp = await _db.Employees
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Company)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Location)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Department)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Designation)
                    .FirstOrDefaultAsync(x => x.Id == employeeId);
                if (emp == null)
                {
                    return NotFound();
                }
                var data = CalculateBreakup(emp, grossValue);
                var empData = new
                {
                    empCode = emp.EmployeeCode,
                    empName = emp.GetFullName(),
                    dept = emp.EmploymentDetails?.Department?.DepartmentName ?? "",
                    desg = emp.EmploymentDetails?.Designation?.DesignationName ?? "",
                    companyName = emp.EmploymentDetails?.Company?.CompanyName ?? "",
                    locationName = emp.EmploymentDetails?.Location?.LocationName ?? ""
                };
                return Json(new { employeeDetails = empData, breakup = data.Result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Save([FromBody] List<EmployeeSalaryBreakup> request)//use transaction -- todo!!
        {
            try
            {
                if (request == null || request.Count == 0)
                {
                    return BadRequest(new { success = false, message = "Invalid or empty request data." });
                }
                int empId = request.First().EmployeeId;
                var existingData = await _db.EmployeeSalaryBreakups
                                    .Where(x => x.EmployeeId == empId)
                                    .ToListAsync();
                if (existingData.Any())
                {
                    existingData.ForEach(x => x.BreakupToDate = DateTime.Now);
                    _db.EmployeeSalaryBreakups.UpdateRange(existingData);
                }
                await _db.EmployeeSalaryBreakups.AddRangeAsync(request);
                await _db.SaveChangesAsync();
                return Json(new { success = true, message = "Salary breakup saved successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        public async Task<IActionResult> GetEmployeeBreakup(int companyId, int locationId, int categoryId)
        {
            try
            {
                var data = await _db.EmployeeSalaryBreakups.Where(x => !x.BreakupToDate.HasValue).Where(b => b.CompanyId == companyId && b.LocationId == locationId && b.CategoryId == categoryId).Include(x => x.Employee)
                    .Where(x => x.Name == "Gross")
                    .Select(x => new
                    {
                        x.EmployeeId,
                        x.Employee!.EmployeeCode,
                        EmployeeName = x.Employee.GetFullName(),
                        Amount = x.Amount.ToString()
                    }).ToListAsync();
                return Json(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        //[HttpGet]
        //public async Task<IActionResult> GetEmployees(int categoryId)
        //{
        //    var empIds = _db.EmployeeSalaryBreakups.Select(x => x.EmployeeId).Distinct().ToList();
        //    var employees = await _db.Employees
        //        .Where(x => x.Status == "Active" && x.EmploymentDetails.SalaryCategoryId == categoryId)
        //        .Where(x => !empIds.Contains(x.Id))
        //        .Select(x => new { Value = x.Id, Text = x.EmployeeCode + " -- " + x.GetFullName() })
        //        .ToListAsync();
        //    return Json(employees);
        //}
        [HttpGet]
        public async Task<IActionResult> GetEmployees(int categoryId)
        {
            var employees = await _db.Employees
                .Where(x =>
                    x.Status == "Active"
                    && x.EmploymentDetails.SalaryCategoryId == categoryId
                )
                .Select(x => new
                {
                    Value = x.Id,
                    Text = x.EmployeeCode + " -- " + x.GetFullName(),

                    HasBreakup = _db.EmployeeSalaryBreakups
                        .Any(s => s.EmployeeId == x.Id)
                })
                .ToListAsync();

            return Json(employees);
        }
        #endregion

        #region Import
        public async Task<IActionResult> Import()
        {
            ViewBag.Companies = await _dropdownService.GetCompanySelectList();
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> ImportData(int CompanyId, int LocationId, IFormFile file_input)
        {
            if (file_input == null || file_input.Length == 0)
                return BadRequest("Excel file is required.");

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var transaction = await _db.Database.BeginTransactionAsync();

            int successCount = 0;
            int errorCount = 0;
            List<int> failedEntries = new();

            try
            {
                using var stream = file_input.OpenReadStream();
                using var package = new ExcelPackage(stream);

                var worksheet = package.Workbook.Worksheets["SalaryBreakup"];
                if (worksheet == null)
                    return BadRequest("SalaryBreakup sheet not found.");

                int rowCount = worksheet.Dimension.End.Row;

                var employeeIds = new List<int>();
                for (int row = 2; row <= rowCount; row++)
                {
                    if (int.TryParse(worksheet.Cells[row, 6].Text, out int empId))
                        employeeIds.Add(empId);
                }

                employeeIds = employeeIds.Distinct().ToList();

                var employees = await _db.Employees
                    .Where(x => employeeIds.Contains(x.Id))
                    .AsNoTracking()
                    .ToDictionaryAsync(x => x.Id);

                var existingBreakups = await _db.EmployeeSalaryBreakups
                    .Where(x => employeeIds.Contains(x.EmployeeId))
                    .ToListAsync();

                var existingBreakupDict = existingBreakups
                    .GroupBy(x => x.EmployeeId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var breakups = new List<EmployeeSalaryBreakup>();

                for (int row = 2; row <= rowCount; row++)
                {
                    if (!int.TryParse(worksheet.Cells[row, 6].Text, out int empId))
                        continue;

                    if (!employees.TryGetValue(empId, out var emp))
                        continue;
                    emp = await _db.Employees
                        .Include(x => x.EmploymentDetails).ThenInclude(x => x.Company)
                        .Include(x => x.EmploymentDetails).ThenInclude(x => x.Location)
                        .Include(x => x.EmploymentDetails).ThenInclude(x => x.Department)
                        .Include(x => x.EmploymentDetails).ThenInclude(x => x.Designation)
                        .FirstOrDefaultAsync(x => x.Id == int.Parse(worksheet.Cells[row, 6].Text));

                    if (existingBreakupDict.TryGetValue(empId, out var existing))
                    {
                        foreach (var item in existing)
                        {
                            item.BreakupToDate = DateTime.Now;
                        }
                    }

                    if (!decimal.TryParse(worksheet.Cells[row, 9].Text, out decimal gross) || gross == 0)
                        continue;

                    Dictionary<string, List<EmployeeSalaryBreakup>> data;

                    try
                    {
                        data = _evaluator.Calculate(emp, gross);
                    }
                    catch
                    {
                        failedEntries.Add(row);
                        errorCount++;
                        continue;
                    }
                    foreach (var key in data.Keys)
                    {
                        breakups.AddRange(data[key]);
                    }

                    successCount++;
                }
                if (existingBreakups.Any())
                    _db.EmployeeSalaryBreakups.UpdateRange(existingBreakups);

                if (breakups.Any())
                    await _db.EmployeeSalaryBreakups.AddRangeAsync(breakups);

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
            if (errorCount == 0)
            {
                TempData["SuccessMessage"] = "Salary Breakup Imported Successfully.";
                return RedirectToAction("Index", "PayrollBreakup");
            }
            return Ok(new
            {
                Success = successCount,
                Error = errorCount,
                FailedEntried = failedEntries
            });
        }
        [HttpGet]
        public async Task<IActionResult> DownloadTemplate(int CompanyId, int LocationId)
        {
            return await DownloadExcelTemplate(CompanyId, LocationId);

        }
        [HttpGet]
        private async Task<IActionResult> DownloadExcelTemplate(int CompanyId, int LocationId)
        {
            try
            {

                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var package = new ExcelPackage();

                var employeeSheet = package.Workbook.Worksheets.Add("SalaryBreakup");
                bool headCheck = _db.PayrollHeadMasters.Any(h => h.CompanyId == CompanyId && h.LocationId == LocationId && h.IsActive && h.IsVisible);
                if (!headCheck)
                {
                    return StatusCode(404, new { message = "No active and visible Payroll Heads found for this Company and Location. Please create them before downloading the template." });
                }

                string[] headers =
                {
                    "Company", "Location", "Department", "Designation", "Salary Category", "System Id", "Employee Code", "Employee Name", "Gross*"
                };

                int i = 0;
                for (i = 0; i < headers.Length; i++)
                {
                    var cell = employeeSheet.Cells[1, i + 1];
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;

                    if (headers[i].EndsWith("*"))
                        cell.Style.Font.Color.SetColor(System.Drawing.Color.Red);
                }
                var categoryIds = await _db.CategoryMasters.Where(x => x.CategoryType == "Salary" && x.Ref_CompanyId == CompanyId && x.Ref_LocationId == LocationId).Select(x => x.CategoryId).ToListAsync();
                var empList = await _db.Employees
                    .Where(x => x.Status == "Active" && x.EmployeeCode != "ETempCode")
                    .Where(x => x.EmploymentDetails != null && x.EmploymentDetails.CompanyId == CompanyId && x.EmploymentDetails.LocationId == LocationId && x.EmploymentDetails.SalaryCategoryId != null && categoryIds.Contains((int)x.EmploymentDetails.SalaryCategoryId))
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Company)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Location)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Department)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Designation)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.SalaryCategory)
                    .Select(x => new
                    {
                        Company = x.EmploymentDetails.Company.CompanyName ?? "",
                        Location = x.EmploymentDetails.Location.LocationName ?? "",
                        Department = x.EmploymentDetails.Department.DepartmentName ?? "",
                        Designation = x.EmploymentDetails.Designation.DesignationName ?? "",
                        SalaryCategory = x.EmploymentDetails.SalaryCategory.CategoryName ?? "",
                        SystemId = x.Id,
                        EmployeeCode = x.EmployeeCode ?? "",
                        EmployeeName = x.GetFullName() ?? ""
                    })
                    .OrderBy(x => x.Company)
                    .ThenBy(x => x.Location)
                    .ThenBy(x => x.Department)
                    .ThenBy(x => x.Designation)
                    .ThenBy(x => x.SalaryCategory)
                    .ThenBy(x => x.EmployeeCode)
                    .ToListAsync();

                if (empList.Count <= 0)
                {
                    return StatusCode(404, new { message = "No Employees found for this Company and Location." });
                }
                var maxRows = empList.Count + 1;
                var count = empList.Count;
                for (i = 0; i < count; i++)
                {
                    employeeSheet.Cells[$"A{i + 2}"].Value = empList[i].Company;
                    employeeSheet.Cells[$"B{i + 2}"].Value = empList[i].Location;
                    employeeSheet.Cells[$"C{i + 2}"].Value = empList[i].Department;
                    employeeSheet.Cells[$"D{i + 2}"].Value = empList[i].Designation;
                    employeeSheet.Cells[$"E{i + 2}"].Value = empList[i].SalaryCategory;
                    employeeSheet.Cells[$"F{i + 2}"].Value = empList[i].SystemId;
                    employeeSheet.Cells[$"G{i + 2}"].Value = empList[i].EmployeeCode;
                    employeeSheet.Cells[$"H{i + 2}"].Value = empList[i].EmployeeName;
                }

                var grossField = employeeSheet.DataValidations.AddCustomValidation($"I2:I{maxRows}");
                grossField.Formula.ExcelFormula = "AND(ISNUMBER(I2), I2>=0, ROUND(I2,2)=I2)";
                grossField.ShowErrorMessage = true;
                grossField.Error = "Only numeric values with up to 2 decimal places are allowed.";


                employeeSheet.Cells.AutoFitColumns();
                employeeSheet.View.FreezePanes(2, 1);

                employeeSheet.Cells[$"I2:I{maxRows}"].Style.Locked = false;
                employeeSheet.Protection.IsProtected = true;
                //employeeSheet.Protection.AllowSelectLockedCells = false;
                //employeeSheet.Protection.AllowSelectUnlockedCells = true;

                employeeSheet.Cells[$"I2:I{maxRows}"].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                employeeSheet.Cells[$"I2:I{maxRows}"].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightYellow);

                var tableRange = employeeSheet.Cells[$"A1:I{maxRows}"];

                // Apply all borders
                tableRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;


                var headerRange = employeeSheet.Cells["A1:I1"];
                headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

                return File(
                    package.GetAsByteArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Salary_Breakup_Template_CompanyId_{CompanyId}_LocationId_{LocationId}.xlsx"
                );
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }


        public async Task<IActionResult> ManualImport()
        {
            ViewBag.Companies = await _dropdownService.GetCompanySelectList();
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> ManualImportData(int CompanyId, int LocationId, int CategoryId, IFormFile file_input)
        {
            if (file_input == null || file_input.Length == 0)
                return BadRequest("Excel file is required.");

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var transaction = await _db.Database.BeginTransactionAsync();
            int successCount = 0;
            int errorCount = 0;
            List<int> failedEntries = new();

            Dictionary<string, List<EmployeeSalaryBreakup>> data;
            try
            {
                using var stream = file_input.OpenReadStream();
                using var package = new ExcelPackage(stream);

                var worksheet = package.Workbook.Worksheets["SalaryBreakup"];
                if (worksheet == null)
                    return BadRequest("SalaryBreakup sheet not found.");

                int rowCount = worksheet.Dimension.End.Row;


                Dictionary<String, PayrollHead>? heads = _db.PayrollHeadMasters
                       .Where(h =>
                           h.CompanyId == CompanyId &&
                           h.LocationId == LocationId &&
                           h.IsActive && h.IsVisible &&
                           h.CategoryBinds.Any(b => b.CategoryId == CategoryId)
                       ).ToDictionary(h => h.HeadName);

                int colCount = worksheet.Dimension.End.Column;

                var headColumnMap = new Dictionary<int, PayrollHead>();

                for (int col = 9; col <= colCount; col++) // after employee fields
                {
                    var headName = worksheet.Cells[2, col].Text?.Trim();

                    if (!string.IsNullOrEmpty(headName) && heads.ContainsKey(headName))
                    {
                        headColumnMap[col] = heads[headName];
                    }
                }

                Employee? emp;
                var breakups = new List<EmployeeSalaryBreakup>();

                for (int row = 3; row <= rowCount; row++)
                {
                    if (string.IsNullOrWhiteSpace(worksheet.Cells[row, 6].Text))
                        continue;
                    if (!int.TryParse(worksheet.Cells[row, 6].Text, out int empId))
                        continue;

                    emp = await _db.Employees
                        .Include(x => x.EmploymentDetails)
                        .FirstOrDefaultAsync(x => x.Id == empId);

                    if (emp == null) continue;

                    var existingData = await _db.EmployeeSalaryBreakups.Where(x => x.EmployeeId == emp.Id && x.BreakupToDate == null).ToListAsync();
                    if (existingData.Any())
                    {
                        existingData.ForEach(x => x.BreakupToDate = DateTime.Now);
                        _db.EmployeeSalaryBreakups.UpdateRange(existingData);
                    }

                    bool hasValidData = false;

                    foreach (var colMap in headColumnMap)
                    {
                        int col = colMap.Key;
                        var head = colMap.Value;

                        var cellText = worksheet.Cells[row, col].Text;

                        if (!decimal.TryParse(cellText, out decimal amount))
                            continue;

                        if (amount == 0)
                            continue;

                        hasValidData = true;

                        breakups.Add(new EmployeeSalaryBreakup
                        {
                            EmployeeId = emp.Id,
                            PayrollHeadId = head.Id,
                            Name = head.FormulaHeadName,
                            PayrollHeadName = head.HeadName,
                            Amount = amount,
                            HeadType = head.HeadType,
                            IsVisible = true,
                            CompanyId = CompanyId,
                            LocationId = LocationId,
                            CategoryId = CategoryId,
                            BreakupFromDate = DateTime.Now,
                            BreakupToDate = null
                        });
                    }
                    if (hasValidData)
                        successCount++;
                    else
                    {
                        failedEntries.Add(row);
                        errorCount++;
                    }
                }
                if (breakups.Any())
                {
                    await _db.EmployeeSalaryBreakups.AddRangeAsync(breakups);
                    await _db.SaveChangesAsync();
                }
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
            if (errorCount == 0)
            {
                TempData["SuccessMessage"] = "Salary Breakup Imported Successfully.";
                return RedirectToAction("Index", "PayrollBreakup");
            }
            return Ok(new
            {
                Success = successCount,
                Error = errorCount,
                FailedEntried = failedEntries
            });
        }
        [HttpGet]
        public async Task<IActionResult> DownloadManualTemplate(int CompanyId, int LocationId, int CategoryId)
        {
            return await DownloadManualExcelTemplate(CompanyId, LocationId, CategoryId);
        }

        [HttpGet]
        private async Task<IActionResult> DownloadManualExcelTemplate(int CompanyId, int LocationId, int CategoryId)
        {
            try
            {

                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var package = new ExcelPackage();

                var employeeSheet = package.Workbook.Worksheets.Add("SalaryBreakup");

                int colIndex = 1;

                //Employee Details Headers
                string[] empHeaders =
                {
                    "Company", "Location", "Department", "Designation", "Salary Category", "System Id", "Employee Code", "Employee Name"
                };
                foreach (var header in empHeaders)
                {
                    var cell = employeeSheet.Cells[2, colIndex];
                    cell.Value = header;
                    cell.Style.Font.Bold = true;
                    colIndex++;
                }


                //Payroll Heads Headers
                var heads = _db.PayrollHeadMasters
                        .Where(h =>
                            h.CompanyId == CompanyId &&
                            h.LocationId == LocationId &&
                            h.IsActive && h.IsVisible &&
                            h.CategoryBinds.Any(b => b.CategoryId == CategoryId)
                        ).ToList();
                if (!heads.Any() || !heads.Any(x => x.HeadName == "Gross"))
                {
                    return StatusCode(404, new { message = "No active and visible Payroll Heads found for this Company and Location. Please create them before downloading the template." });
                }
                List<String> order = _evaluator.GetEvaluationOrder(heads);

                // Map heads by name for ordering
                var headMap = heads.ToDictionary(h => h.FormulaHeadName);

                // Ordered heads
                var orderedHeads = order
                    .Where(o => headMap.ContainsKey(o))
                    .Select(o => headMap[o])
                    .ToList();

                // Group by HeadType
                var groupedHeads = orderedHeads
                    .GroupBy(h => h.HeadType)
                    .ToList();

                int startCol = colIndex;

                foreach (var group in groupedHeads)
                {
                    int groupStart = colIndex;

                    foreach (var head in group)
                    {
                        var cell = employeeSheet.Cells[2, colIndex];
                        cell.Value = head.HeadName;
                        cell.Style.Font.Bold = true;
                        cell.Style.Font.Color.SetColor(System.Drawing.Color.Red);
                        colIndex++;
                    }

                    int groupEnd = colIndex - 1;

                    // Merge section header
                    var sectionCell = employeeSheet.Cells[1, groupStart, 1, groupEnd];
                    sectionCell.Merge = true;
                    sectionCell.Value = group.Key; // HeadType
                    sectionCell.Style.Font.Bold = true;
                    sectionCell.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                }
                var categoryIds = await _db.CategoryMasters.Where(x => x.CategoryType == "Salary" && x.Ref_CompanyId == CompanyId && x.Ref_LocationId == LocationId).Select(x => x.CategoryId).ToListAsync();
                var empList = await _db.Employees
                    .Where(x => x.Status == "Active" && x.EmployeeCode != "ETempCode")
                    .Where(x => x.EmploymentDetails != null && x.EmploymentDetails.CompanyId == CompanyId && x.EmploymentDetails.LocationId == LocationId && x.EmploymentDetails.SalaryCategoryId != null && categoryIds.Contains((int)x.EmploymentDetails.SalaryCategoryId))
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Company)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Location)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Department)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.Designation)
                    .Include(x => x.EmploymentDetails).ThenInclude(x => x.SalaryCategory)
                    .Select(x => new
                    {
                        Company = x.EmploymentDetails.Company.CompanyName ?? "",
                        Location = x.EmploymentDetails.Location.LocationName ?? "",
                        Department = x.EmploymentDetails.Department.DepartmentName ?? "",
                        Designation = x.EmploymentDetails.Designation.DesignationName ?? "",
                        SalaryCategory = x.EmploymentDetails.SalaryCategory.CategoryName ?? "",
                        SystemId = x.Id,
                        EmployeeCode = x.EmployeeCode ?? "",
                        EmployeeName = x.GetFullName() ?? ""
                    })
                    .OrderBy(x => x.Company)
                    .ThenBy(x => x.Location)
                    .ThenBy(x => x.Department)
                    .ThenBy(x => x.Designation)
                    .ThenBy(x => x.SalaryCategory)
                    .ThenBy(x => x.EmployeeCode)
                    .ToListAsync();
                if (empList.Count <= 0)
                {
                    return StatusCode(404, new { message = "No Employees found for this Company and Location." });
                }

                employeeSheet.Cells[1, 1, 1, empHeaders.Length].Merge = true;
                employeeSheet.Cells[1, 1].Value = "Employee Details";
                employeeSheet.Cells[1, 1].Style.Font.Bold = true;
                employeeSheet.Cells[1, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                for (int i = 0; i < empList.Count; i++)
                {
                    int row = i + 3;

                    employeeSheet.Cells[row, 1].Value = empList[i].Company;
                    employeeSheet.Cells[row, 2].Value = empList[i].Location;
                    employeeSheet.Cells[row, 3].Value = empList[i].Department;
                    employeeSheet.Cells[row, 4].Value = empList[i].Designation;
                    employeeSheet.Cells[row, 5].Value = empList[i].SalaryCategory;
                    employeeSheet.Cells[row, 6].Value = empList[i].SystemId;
                    employeeSheet.Cells[row, 7].Value = empList[i].EmployeeCode;
                    employeeSheet.Cells[row, 8].Value = empList[i].EmployeeName;
                }

                int maxRows = empList.Count + 2;
                int headStartCol = empHeaders.Length + 1;
                int headEndCol = colIndex - 1;

                for (int col = headStartCol; col <= headEndCol; col++)
                {
                    var range = employeeSheet.Cells[3, col, maxRows, col];

                    var validation = employeeSheet.DataValidations.AddCustomValidation(range.Address);
                    validation.Formula.ExcelFormula = $"AND(ISNUMBER({employeeSheet.Cells[3, col].Address}), {employeeSheet.Cells[3, col].Address}>=0, ROUND({employeeSheet.Cells[3, col].Address},2)={employeeSheet.Cells[3, col].Address})";
                    validation.ShowErrorMessage = true;
                    validation.Error = "Only numeric values with up to 2 decimal places are allowed.";

                    // Unlock + Color
                    range.Style.Locked = false;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightYellow);
                }

                employeeSheet.Protection.IsProtected = true;
                //employeeSheet.Protection.AllowSelectLockedCells = false;
                //employeeSheet.Protection.AllowSelectUnlockedCells = true;

                employeeSheet.Cells.AutoFitColumns();
                employeeSheet.View.FreezePanes(3, 1);

                var tableRange = employeeSheet.Cells[1, 1, maxRows, headEndCol];

                // Apply all borders
                tableRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;


                var headerRange = employeeSheet.Cells[1, 1, 2, headEndCol];
                headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

                return File(
                    package.GetAsByteArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Manual_Salary_Breakup_Template_CompanyId_{CompanyId}_LocationId_{LocationId}_CategoryId_{CategoryId}.xlsx"
                );
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
        #endregion

        #region Export
        public async Task<IActionResult> ExportData(int companyId, int locationId, int categoryId)
        {
            var heads = _db.PayrollHeadMasters
                    .Where(h =>
                        h.CompanyId == companyId &&
                        h.LocationId == locationId &&
                        h.IsActive && h.IsVisible &&
                        h.CategoryBinds.Any(b => b.CategoryId == categoryId)
                    )
                    .ToList();
            var headIds = heads.Select(h => h.Id).ToList();
            if (heads.Count <= 0)
            {
                return StatusCode(404, new { message = "No payroll heads found for the specified criteria." });
            }

            var order = _evaluator.GetEvaluationOrder(heads);

            var data = _db.EmployeeSalaryBreakups
                .Where(b => b.BreakupToDate == null && b.IsVisible)
                .Where(x => headIds.Contains(x.PayrollHeadId))
                .GroupBy(x => x.EmployeeId)
                .ToDictionary(
                    g => g.Key,
                    g => g.ToDictionary(
                        x => x.Name,
                        x => x.Amount
                    )
                );
            if (data.Count <= 0)
            {
                return StatusCode(404, new { message = "No salary breakup data found for the specified criteria." });
            }

            var employees = _db.Employees.Where(x => x.EmploymentDetails != null && x.EmploymentDetails.CompanyId == companyId && x.EmploymentDetails.LocationId == locationId && x.EmploymentDetails.SalaryCategoryId == categoryId).ToDictionary(e => e.Id);
            if (employees.Count <= 0)
            {
                return StatusCode(404, new { message = "No employees found for the specified criteria." });
            }


            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("Salary");

                int col = 1;

                // Fixed columns
                ws.Cells[1, col++].Value = "EmployeeCode";
                ws.Cells[1, col++].Value = "EmployeeName";

                // Dynamic columns from order
                foreach (var head in order)
                {
                    ws.Cells[1, col++].Value = head;
                }

                int row = 2;

                foreach (var emp in data)
                {
                    var employeeId = emp.Key;
                    var salaryDict = emp.Value;

                    col = 1;
                    if (!employees.TryGetValue(employeeId, out var empTemp))
                    {
                        continue;
                    }
                    ws.Cells[row, col++].Value = employees[employeeId]?.EmployeeCode;
                    ws.Cells[row, col++].Value = employees[employeeId]?.GetFullName();

                    foreach (var head in order)
                    {
                        // Try get value, else 0 or null
                        if (salaryDict.TryGetValue(head, out var amount))
                        {
                            ws.Cells[row, col++].Value = amount;
                        }
                        else
                        {
                            ws.Cells[row, col++].Value = 0; // or leave empty
                        }
                    }

                    row++;
                }

                // Auto-fit columns
                ws.Cells[ws.Dimension.Address].AutoFitColumns();
                ws.View.FreezePanes(2, 1);

                ws.Protection.IsProtected = true;

                int totalColumns = 2 + order.Count;
                int maxRows = row - 1;

                string lastColumnLetter = OfficeOpenXml.ExcelCellAddress.GetColumnLetter(totalColumns);

                var tableRange = ws.Cells[$"A1:{lastColumnLetter}{maxRows}"];

                // Apply borders
                tableRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                tableRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                var headerRange = ws.Cells[$"A1:{lastColumnLetter}1"];

                headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

                // Optional enhancements
                headerRange.Style.Font.Bold = true;
                headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                return File(
                    package.GetAsByteArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Salary_Breakup_Export_{DateTime.Now:ddMMyyyy}_CompanyId_{companyId}_LocationId_{locationId}_CategoryId_{categoryId}.xlsx"
                );
            }
        }
        #endregion
    }
}
