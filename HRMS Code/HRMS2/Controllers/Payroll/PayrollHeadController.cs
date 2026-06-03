using System.Security.Claims;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers.Payroll
{
    [Authorize]
    public class PayrollHeadController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly PermissionHelper _permissionHelper;
        private readonly IDropdownService _dropdownService;
        private readonly NumberSeriesCodeGeneratorService _numberSeriesCodeGeneratorService;

        public PayrollHeadController(
            HRMSDbContext db,
            PermissionHelper permissionHelper,
            IDropdownService dropdownService,
            NumberSeriesCodeGeneratorService numberSeriesCodeGeneratorService)
        {
            _db = db;
            _permissionHelper = permissionHelper;
            _dropdownService = dropdownService;
            _numberSeriesCodeGeneratorService = numberSeriesCodeGeneratorService;
        }

        #region Index List Page
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _db.Pages
                .Where(p => p.PageName == "Payroll Head")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
            }

            // Permissions
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canView = false;
            var canAdd = false;
            var canDelete = false;
            var canEdit = false;
            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = true;
            }
            else if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }
            else
            {
                canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
                canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
                canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
                canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
                //var canMasking = await _permissionHelper.HasPermissionAsync(pageId, 7);
            }
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            //ViewBag.CanMasking = canMasking;

            int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var allowedCompanies = await _dropdownService.GetAccessibleCompanyIdsAsync(userId);
            var allowedLocations = await _dropdownService.GetAccessibleLocationIdsAsync(userId);

            var payrollHeads = canView
                ? await _db.PayrollHeadMasters
                    .Include(p => p.Company)
                    .Include(p => p.Location)
                    .Where(p => allowedCompanies.Contains(p.CompanyId))
                    .Where(p => allowedLocations.Contains(p.LocationId))
                    .OrderBy(p => p.Id)
                    .ToListAsync()
                : new List<PayrollHead>();
            return View(payrollHeads);
        }
        #endregion
        #region Details Page
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var payrollHead = await _db.PayrollHeadMasters
                .Include(p => p.Company)
                .Include(p => p.Location)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (payrollHead == null)
            {
                return NotFound();
            }
            var categoryBinds = await _db.PayrollHeadCategoryBinds
                                        .Where(x => x.PayrollHeadId == payrollHead.Id)
                                        .Include(x => x.Category)
                                        .ToListAsync();
            ViewBag.Categories = categoryBinds.Select(x => x.Category.CategoryName).ToList();
            ViewBag.Configurations = _db.PayrollConfigurations.Where(x => x.PayrollHeadId == id).Select(x => x.Id).FirstOrDefault();
            return View(payrollHead);
        }
        #endregion
        #region Upsert
        [HttpGet]
        public async Task<IActionResult> Upsert(int? id)
        {
            var vm = new PayrollHeadMasterVM();
            if (id != null && id != 0)
            {
                var payrollHead = await _db.PayrollHeadMasters.FindAsync(id);
                if (payrollHead == null)
                {
                    return NotFound();
                }
                vm.PayrollHeadId = payrollHead.Id;
                vm.HeadCode = payrollHead.HeadCode;
                vm.HeadName = payrollHead.HeadName;
                vm.FormulaHeadName = payrollHead.FormulaHeadName;
                vm.HeadType = payrollHead.HeadType;
                vm.FromDate = payrollHead.FromDate;
                vm.ToDate = payrollHead.ToDate;
                vm.IsActive = payrollHead.IsActive;
                vm.CompanyId = payrollHead.CompanyId;
                vm.LocationId = payrollHead.LocationId;
                vm.isVisible = payrollHead.IsVisible;
                vm.SelectedCategoryIds = _db.PayrollHeadCategoryBinds
                                                .Where(x => x.PayrollHeadId == payrollHead.Id)
                                                .Select(x => x.CategoryId)
                                                .ToList();

                ViewBag.Configurations = _db.PayrollConfigurations.Where(x => x.PayrollHeadId == id).Select(x => x.Id).FirstOrDefault();
            }
            vm.Companies = await _dropdownService.GetCompanySelectList();
            if (vm.CompanyId != 0)
            {
                vm.Locations = await _dropdownService.GetLocationSelectList(vm.CompanyId);
            }
            if (vm.LocationId != 0)
            {
                vm.Categories = await _dropdownService.GetCategorySelectList(vm.LocationId, "Salary");
            }
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(PayrollHeadMasterVM vm, int? NumberSeriesId)
        {
            try
            {

                if (await _db.PayrollHeadMasters.AnyAsync(x => x.HeadName == vm.HeadName && x.Id != vm.PayrollHeadId && x.CompanyId == vm.CompanyId && x.LocationId == vm.LocationId))
                {
                    ModelState.AddModelError("HeadName", "Head Name already exists.");
                }

                if (await _db.PayrollHeadMasters.AnyAsync(x => x.FormulaHeadName == vm.FormulaHeadName && x.Id != vm.PayrollHeadId && x.CompanyId == vm.CompanyId && x.LocationId == vm.LocationId))
                {
                    ModelState.AddModelError("FormulaHeadName", "Formula Head Name already exists.");
                }
                if (!ModelState.IsValid)
                {
                    vm.Companies = await _dropdownService.GetCompanySelectList();
                    vm.Locations = await _dropdownService.GetLocationSelectList(vm.CompanyId);
                    vm.Categories = await _dropdownService.GetCategorySelectList(vm.LocationId, "Salary");
                    return View(vm);
                }
                PayrollHead model;
                if (vm.PayrollHeadId == 0)
                {
                    model = new PayrollHead
                    {
                        HeadCode = vm.HeadCode,
                        HeadName = vm.HeadName,
                        FormulaHeadName = vm.FormulaHeadName,
                        HeadType = vm.HeadType,
                        FromDate = DateTime.Now,
                        IsActive = true,
                        CreatedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value),
                        CreatedDate = DateTime.Now,
                        ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value),
                        ModifiedDate = DateTime.Now,
                        CompanyId = vm.CompanyId,
                        LocationId = vm.LocationId,
                        IsVisible = vm.isVisible
                    };

                    _db.PayrollHeadMasters.Add(model);
                    var savedResult = await _db.SaveChangesAsync();
                    if (savedResult > 0)
                    {
                        var seqResult = await _numberSeriesCodeGeneratorService.UpdateNumberSeriesSequenceAsync(NumberSeriesId ?? 0, model.HeadCode);
                        if (!seqResult.Success)
                        {
                            ModelState.AddModelError("HeadCode", seqResult.Error);
                        }
                        if (!ModelState.IsValid)
                        {
                            vm.Companies = await _dropdownService.GetCompanySelectList();
                            vm.Locations = await _dropdownService.GetLocationSelectList(vm.CompanyId);
                            vm.Categories = await _dropdownService.GetCategorySelectList(vm.LocationId, "Salary");
                            return View(vm);
                        }
                    }

                    // Save category relations
                    foreach (var catId in vm.SelectedCategoryIds)
                    {
                        _db.PayrollHeadCategoryBinds.Add(new PayrollHeadCategoryBind
                        {
                            PayrollHeadId = model.Id,
                            CategoryId = catId
                        });
                    }

                    TempData["SuccessMessage"] = "Payroll Head created successfully!";
                    var selectedCategoriesList = vm.SelectedCategoryIds.ToList();
                    int count = _db.EmployeeSalaryBreakups.Where(x => x.BreakupToDate == null)
                        .Where(x => x.Employee != null)
                        .Where(e => selectedCategoriesList.Contains(e.Employee.EmploymentDetails.SalaryCategoryId ?? 0))
                        .GroupBy(x => x.EmployeeId).Count();
                    if (count != 0)
                    {
                        TempData["ErrorMessage"] = $"Payroll cannot be processed until the employee breakup for {count} employees in the selected categories is updated.";
                    }
                }
                else
                {
                    model = await _db.PayrollHeadMasters.FindAsync(vm.PayrollHeadId);
                    if (model == null)
                        return NotFound();

                    // Validate dates
                    if (vm.ToDate != null && vm.FromDate > vm.ToDate)
                    {
                        ModelState.AddModelError("ToDate", "To Date must be greater than or equal to From Date.");
                        vm.Companies = await _dropdownService.GetCompanySelectList();
                        vm.Locations = await _dropdownService.GetLocationSelectList(vm.CompanyId);
                        vm.Categories = await _dropdownService.GetCategorySelectList(vm.LocationId, "Salary");
                        return View(vm);
                    }

                    // Update fields
                    model.HeadName = vm.HeadName;
                    model.FormulaHeadName = vm.FormulaHeadName;
                    model.HeadType = vm.HeadType;
                    model.FromDate = vm.FromDate;
                    model.ToDate = vm.ToDate;
                    model.IsActive = vm.ToDate == null;
                    model.CompanyId = vm.CompanyId;
                    model.LocationId = vm.LocationId;
                    model.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    model.ModifiedDate = DateTime.Now;
                    model.IsVisible = vm.isVisible;

                    // Update payroll-head
                    _db.PayrollHeadMasters.Update(model);

                    // Update category mapping
                    var oldCats = _db.PayrollHeadCategoryBinds.Where(x => x.PayrollHeadId == model.Id);
                    _db.PayrollHeadCategoryBinds.RemoveRange(oldCats);

                    foreach (var catId in vm.SelectedCategoryIds)
                    {
                        _db.PayrollHeadCategoryBinds.Add(new PayrollHeadCategoryBind
                        {
                            PayrollHeadId = model.Id,
                            CategoryId = catId
                        });
                    }

                    TempData["SuccessMessage"] = "Payroll Head updated successfully!";
                    var selectedCategoriesList = vm.SelectedCategoryIds.ToList();
                    int count = _db.EmployeeSalaryBreakups.Where(x => x.BreakupToDate == null)
                        .Where(x => x.Employee != null)
                        .Where(e => selectedCategoriesList.Contains(e.Employee.EmploymentDetails.SalaryCategoryId ?? 0))
                        .GroupBy(x => x.EmployeeId).Count();
                    if (count != 0)
                    {
                        TempData["ErrorMessage"] = $"Payroll cannot be processed until the employee breakup for {count} employees in the selected categories is updated.";
                    }
                }
                await _db.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);

            }
        }
        #endregion
        #region Delete
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var payrollHead = await _db.PayrollHeadMasters.FindAsync(id);
                bool temp = _db.EmployeeSalaryBreakups.Any(x => x.PayrollHeadId == id && x.BreakupToDate == null);
                if (temp)
                {
                    return BadRequest("Cannot remove head as there is active salary breakup for this.");
                }
                if (payrollHead != null)
                {
                    _db.PayrollHeadMasters.Remove(payrollHead);
                }
                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = "Payroll Head deleted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        #endregion

        #region API Calls

        [HttpGet]
        public async Task<IActionResult> GetDropDowns(int companyId, int locationId)
        {
            var categories = await _dropdownService.GetCategorySelectList(locationId, "Salary");
            var result = await _numberSeriesCodeGeneratorService.GetNextCodeReadOnlyAsync(companyId, locationId, "PayrollHead", DateTime.Now);
            if (result.Success == false)
            {
                return StatusCode(404, result.Error);
            }
            return Json(new { categories, Code = result.Code, NumberSeriesId = result.NumberSeriesId });
        }

        #endregion
    }
}

