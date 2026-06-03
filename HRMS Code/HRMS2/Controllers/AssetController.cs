using System.Security.Claims;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    [Authorize]
    public class AssetController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _db;
        private readonly NumberSeriesCodeGeneratorService _numberSeriesCodeGeneratorService;
        private readonly IDropdownService _dropdownService;

        public AssetController(
            HRMSDbContext db,
            PermissionHelper permissionHelper,
            NumberSeriesCodeGeneratorService numberSeriesCodeGeneratorService,
            IDropdownService dropdownService)
        {
            _db = db;
            _permissionHelper = permissionHelper;
            _numberSeriesCodeGeneratorService = numberSeriesCodeGeneratorService;
            _dropdownService = dropdownService;
        }

        public async Task<IActionResult> Index()
        {
            var pageId = await _db.Pages
                .Where(p => p.PageName == "Asset")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found.");
            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

            if (canNoAccess)
                return RedirectToAction("AccessDenied", "Login");

            if (canFullAccess)
                canAdd = canEdit = canDelete = canView = true;
            int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var allowedCompanies = await _dropdownService.GetAccessibleCompanyIdsAsync(userId);
            var allowedLocations = await _dropdownService.GetAccessibleLocationIdsAsync(userId);

            var list = new List<Asset>();
            if (canView)
            {
                list = await _db.Assets.Include(x => x.AssetCategory)
                                        .Where(a => allowedCompanies.Contains(a.CompanyId))
                                        .Where(a => allowedLocations.Contains(a.LocationId))
                                        .ToListAsync();
            }
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            return View(list);
        }
        public async Task<IActionResult> Upsert(int? id)
        {
            Asset model = new Asset();
            if (id != null && id != 0)
            {
                model = await _db.Assets.FindAsync(id);
                if (model == null)
                {
                    return NotFound();
                }
            }
            await LoadDropdowns(model != null ? model.CompanyId : 0, model != null ? model.LocationId : 0);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Asset asset, int? NumberSeriesId)
        {
            try
            {
                if (asset.FromDate > asset.ToDate)
                {
                    ModelState.AddModelError(nameof(Asset.ToDate), "To Date cannot be before From Date.");
                }
                if (!ModelState.IsValid)
                {
                    await LoadDropdowns(asset.CompanyId, asset.LocationId);
                    return View(asset);
                }
                if (asset.ToDate <= DateTime.Now)
                {
                    asset.IsActive = false;
                }
                if (asset.Id == 0)
                {
                    asset.CreatedDate = DateTime.Now;
                    asset.CreatedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    asset.ModifiedDate = DateTime.Now;
                    asset.ModifiedBy = asset.CreatedBy;
                    await _db.Assets.AddAsync(asset);
                }
                else
                {
                    asset.ModifiedDate = DateTime.Now;
                    asset.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    _db.Assets.Update(asset);
                }
                var savedResult = await _db.SaveChangesAsync();
                if (savedResult > 0)
                {
                    var seqResult = await _numberSeriesCodeGeneratorService.UpdateNumberSeriesSequenceAsync(NumberSeriesId ?? 0, asset.AssetCode);
                    if (!seqResult.Success)
                    {
                        ModelState.AddModelError(nameof(Asset.AssetCode), seqResult.Error);
                    }
                    if (!ModelState.IsValid)
                    {
                        await LoadDropdowns(asset.CompanyId, asset.LocationId);
                        return View(asset);
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.Assets.FindAsync(id);
            if (entity != null)
                _db.Assets.Remove(entity);

            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Asset deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        #region Helper Functions
        private async Task<IActionResult> LoadDropdowns(int companyId, int locationId)
        {
            ViewBag.Companies = await _dropdownService.GetCompanySelectList();
            if (companyId != 0)
            {
                ViewBag.Locations = await _dropdownService.GetLocationSelectList(companyId);
            }
            ViewBag.AssetTypes = await _dropdownService.GetLookupSelectListId("LKP0015");
            return Ok();
        }
        #endregion
        #region API Calls
        [HttpGet]
        public async Task<IActionResult> GetLookups(int companyId, int locationId)
        {
            var lookups = await _dropdownService.GetLookupSelectListId("LKP0015");
            var result = await _numberSeriesCodeGeneratorService.GetNextCodeReadOnlyAsync(companyId, locationId, "Asset", DateTime.Now);
            if (result.Success == false)
            {
                return StatusCode(404, result.Error);
            }
            return Json(new { lookups, result.Code, NumberSeriesId = result.NumberSeriesId });
        }
        #endregion
    }
}
