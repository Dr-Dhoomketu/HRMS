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
    public class PayrollVariableHeadController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly PermissionHelper _permissionHelper;
        private readonly IDropdownService _dropdownService;

        public PayrollVariableHeadController(
            HRMSDbContext db,
            PermissionHelper permissionHelper,
            IDropdownService dropdownService)
        {
            _db = db;
            _permissionHelper = permissionHelper;
            _dropdownService = dropdownService;
        }

        #region Index List Page
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _db.Pages
                .Where(p => p.PageName == "Payroll Head")//have to change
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

            var varaibleHeads = canView
                ? await _db.PayrollVariableHeadMasters
                    .Include(p => p.Company)
                    .Include(p => p.Location)
                    .Where(p => allowedCompanies.Contains(p.CompanyId))
                    .Where(p => allowedLocations.Contains(p.LocationId))
                    .OrderBy(p => p.Id)
                    .ToListAsync()
                : new List<PayrollVariableHead>();
            return View(varaibleHeads);
        }
        #endregion
        #region Upsert
        [HttpGet]
        public async Task<IActionResult> Upsert(int? id)
        {
            var vm = new PayrollVariableHeadMasterVM();
            if (id == null)
            {
                var lastCode = _db.PayrollVariableHeadMasters
                    .OrderByDescending(d => d.Id)
                    .Select(d => d.HeadCode)
                    .FirstOrDefault();
                string newCode = string.IsNullOrEmpty(lastCode)
                        ? "VD001"
                        : $"VD{(int.Parse(lastCode.Replace("VD", "")) + 1):D3}";
                vm.HeadCode = newCode;
            }
            else
            {
                var variableHead = await _db.PayrollVariableHeadMasters.FindAsync(id);
                if (variableHead == null)
                {
                    return NotFound();
                }
                vm.Id = variableHead.Id;
                vm.HeadCode = variableHead.HeadCode;
                vm.HeadName = variableHead.HeadName;
                vm.DeductionType = variableHead.DeductionType;
                vm.FromDate = variableHead.FromDate;
                vm.ToDate = variableHead.ToDate;
                vm.IsActive = variableHead.IsActive;
                vm.CompanyId = variableHead.CompanyId;
                vm.LocationId = variableHead.LocationId;
                vm.SelectedCategoryIds = _db.PayrollVariableHeadCategoryBinds
                                                .Where(x => x.Id == variableHead.Id)
                                                .Select(x => x.CategoryId)
                                                .ToList();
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
        public async Task<IActionResult> Upsert(PayrollVariableHeadMasterVM vm)
        {
            try
            {

                if (await _db.PayrollVariableHeadMasters.AnyAsync(x => x.HeadName == vm.HeadName && x.Id != vm.Id && x.CompanyId == vm.CompanyId && x.LocationId == vm.LocationId))
                {
                    ModelState.AddModelError("HeadName", "Head Name already exists.");
                }
                if (!ModelState.IsValid)
                {
                    vm.Companies = await _dropdownService.GetCompanySelectList();
                    vm.Locations = await _dropdownService.GetLocationSelectList(vm.CompanyId);
                    vm.Categories = await _dropdownService.GetCategorySelectList(vm.LocationId, "Salary");
                    return View(vm);
                }
                PayrollVariableHead model;
                if (vm.Id == 0)
                {
                    model = new PayrollVariableHead
                    {
                        HeadCode = vm.HeadCode,
                        HeadName = vm.HeadName,
                        DeductionType = vm.DeductionType,
                        FromDate = DateTime.Now,
                        IsActive = true,
                        CreatedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value),
                        CreatedDate = DateTime.Now,
                        ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value),
                        ModifiedDate = DateTime.Now,
                        CompanyId = vm.CompanyId,
                        LocationId = vm.LocationId
                    };

                    _db.PayrollVariableHeadMasters.Add(model);
                    await _db.SaveChangesAsync();

                    // Save category relations
                    foreach (var catId in vm.SelectedCategoryIds)
                    {
                        _db.PayrollVariableHeadCategoryBinds.Add(new PayrollVariableHeadCategoryBind
                        {
                            Id = model.Id,
                            CategoryId = catId
                        });
                    }

                    TempData["SuccessMessage"] = "Variable Deduction Head created successfully!";
                }
                else
                {
                    model = await _db.PayrollVariableHeadMasters.FindAsync(vm.Id);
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
                    model.DeductionType = vm.DeductionType;
                    model.FromDate = vm.FromDate;
                    model.ToDate = vm.ToDate;
                    model.IsActive = vm.ToDate == null;
                    model.CompanyId = vm.CompanyId;
                    model.LocationId = vm.LocationId;
                    model.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    model.ModifiedDate = DateTime.Now;

                    _db.PayrollVariableHeadMasters.Update(model);

                    // Update category mapping
                    var oldCats = _db.PayrollVariableHeadCategoryBinds.Where(x => x.Id == model.Id);
                    _db.PayrollVariableHeadCategoryBinds.RemoveRange(oldCats);

                    foreach (var catId in vm.SelectedCategoryIds)
                    {
                        _db.PayrollVariableHeadCategoryBinds.Add(new PayrollVariableHeadCategoryBind
                        {
                            Id = model.Id,
                            CategoryId = catId
                        });
                    }

                    TempData["SuccessMessage"] = "Payroll Head updated successfully!";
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
    }
}

