using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;

public class DesignationController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly PermissionHelper _permissionHelper;
    private readonly UserAccessHelper _userAccess;
    private readonly CommonExpiryService _commonExpiryService;

    public DesignationController(
        HRMSDbContext context,
        PermissionHelper permissionHelper,
        UserAccessHelper userAccess, CommonExpiryService commonExpiryService)
    {
        _context = context;
        _permissionHelper = permissionHelper;
        _userAccess = userAccess;
        _commonExpiryService = commonExpiryService;

    }
    public async Task<IActionResult> List()
    {
        await _commonExpiryService.AutoDeactivateAsync(
            _context.DesignationMasters
                .Where(x => x.IsActive && x.ToDate != null && x.ToDate <= DateTime.Today),
            x => x.IsActive = false
        );

        var pageId = await _context.Pages
            .Where(p => p.PageName == "Designation")
            .Select(p => p.PageID)
            .FirstOrDefaultAsync();

        if (pageId == Guid.Empty)
            return NotFound("Page not found.");

        var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
        var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
        var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
        var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
        var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
        var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

        if (canNoAccess)
            return RedirectToAction("AccessDenied", "Login");

        if (canFullAccess)
            canView = canAdd = canEdit = canDelete = true;

        if (!canView)
            return RedirectToAction("AccessDenied", "Login");

        var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();

        var designations = await _context.DesignationMasters
            .Include(d => d.Company)
            .Include(d => d.Location)
            .Where(d => accessibleCompanies.Contains(d.Ref_CompanyId))
            .ToListAsync();

        ViewBag.CanAdd = canAdd;
        ViewBag.CanEdit = canEdit;
        ViewBag.CanDelete = canDelete;
        ViewBag.CanView = canView;

        return View(designations);
    }

    public async Task<IActionResult> Index(int? id)
    {
        var model = new DesignationViewModel();

        var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();

        // var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync(model.CompanyId);

        if (id.HasValue)
        {
            var des = await _context.DesignationMasters
                .FirstOrDefaultAsync(d => d.DesigId == id.Value);

            if (des == null)
                return NotFound();

            model = new DesignationViewModel
            {
                DesigId = des.DesigId,
                CompanyId = des.Ref_CompanyId,
                LocationId = des.Ref_LocationId,
                DesignationCode = des.DesignationCode,
                DesignationName = des.DesignationName,
                Level = des.Level,
                IsActive = des.IsActive,
                Description = des.Description,
                FromDate = des.FromDate,
                ToDate = des.ToDate
            };
        }
        else
        {
            var lastCode = await _context.DesignationMasters
                .OrderByDescending(d => d.DesigId)
                .Select(d => d.DesignationCode)
                .FirstOrDefaultAsync();

            model.DesignationCode = string.IsNullOrEmpty(lastCode)
                ? "DESG001"
                : $"DESG{(int.Parse(lastCode.Replace("DESG", "")) + 1):D3}";
        }

        model.Companies = await _context.CompanyMasters
            .Where(c => c.IsActive)
            .Where(c => accessibleCompanies.Contains(c.CompanyId))
            .Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName
            }).ToListAsync();

        if (model.CompanyId > 0)
        {
            var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync(model.CompanyId);

            model.Locations = await _context.LocationMasters
                .Where(l => l.IsActive)
                .Where(l => accessibleLocations.Contains(l.LocationId))
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName
                }).ToListAsync();
        }
        else
        {
            model.Locations = new List<SelectListItem>(); //LIST
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(DesignationViewModel model, string actionType)
    {
        ModelState.Remove("actionType");

        if (model.FromDate.HasValue && model.ToDate.HasValue &&
            model.ToDate < model.FromDate)
        {
            ModelState.AddModelError("ToDate", "To Date must be greater than or equal to From Date.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model);
            return View(model);
        }

        int userId = GetLoggedInUserId();
        DateTime now = DateTime.Now;

        // 🔥 FIND EXISTING RECORD (BY ID OR CODE)
        var entity = await _context.DesignationMasters
            .FirstOrDefaultAsync(d =>
                d.DesigId == model.DesigId ||
                d.DesignationCode == model.DesignationCode);

        if (entity != null)
        {
            // ✅ UPDATE
            entity.Ref_CompanyId = model.CompanyId;
            entity.Ref_LocationId = model.LocationId;
            entity.DesignationCode = model.DesignationCode;
            entity.DesignationName = model.DesignationName;
            entity.Level = model.Level;
            entity.Description = model.Description;
            entity.FromDate = model.FromDate;
            entity.ToDate = model.ToDate;

            entity.IsActive = model.FromDate.HasValue &&
                             (!model.ToDate.HasValue || model.ToDate.Value.Date >= DateTime.Today);

            entity.ModifiedBy = userId;
            entity.ModifiedDate = now;

            _context.DesignationMasters.Update(entity);
        }
        else
        {
            // ✅ INSERT
            var lastCode = await _context.DesignationMasters
                .Where(d => d.Ref_CompanyId == model.CompanyId &&
                            d.Ref_LocationId == model.LocationId)
                .OrderByDescending(d => d.DesigId)
                .Select(d => d.DesignationCode)
                .FirstOrDefaultAsync();

            int nextNumber = 1;

            if (!string.IsNullOrEmpty(lastCode))
            {
                var numPart = lastCode.Replace("DESG", "");
                int.TryParse(numPart, out nextNumber);
                nextNumber++;
            }

            string newCode = $"DESG{nextNumber:D3}";

            _context.DesignationMasters.Add(new DesignationMaster
            {
                Ref_CompanyId = model.CompanyId,
                Ref_LocationId = model.LocationId,
                DesignationCode = newCode,
                DesignationName = model.DesignationName,
                Level = model.Level,
                Description = model.Description,
                FromDate = model.FromDate,
                ToDate = model.ToDate,
                IsActive = true,
                CreatedBy = userId,
                CreatedDate = now
            });
        }

        await _context.SaveChangesAsync();

        return actionType == "save_more"
            ? RedirectToAction("Index")
            : RedirectToAction("List");
    }
    public async Task<IActionResult> GetLocations(int companyId)
    {
        var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync(companyId);

        var locations = await _context.LocationMasters
            .Where(l => l.IsActive)
            .Where(l => accessibleLocations.Contains(l.LocationId))
            .Select(l => new SelectListItem
            {
                Value = l.LocationId.ToString(),
                Text = l.LocationName
            })
            .ToListAsync();

        return Json(locations);
    }
    //private async Task LoadDropdownsAsync(DesignationViewModel model)
    //{
    //    var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();
    //    var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync(model.CompanyId);

    //    model.Companies = await _context.CompanyMasters
    //        .Where(c => c.IsActive)
    //        .Where(c => accessibleCompanies.Contains(c.CompanyId))
    //        .Select(c => new SelectListItem
    //        {
    //            Value = c.CompanyId.ToString(),
    //            Text = c.CompanyName,
    //            Selected = c.CompanyId == model.CompanyId   // KEEP SELECTED
    //        })
    //        .ToListAsync();

    //    model.Locations = await _context.LocationMasters
    //        .Where(l => l.IsActive)
    //        .Where(l => accessibleLocations.Contains(l.LocationId))
    //        .Select(l => new SelectListItem
    //        {
    //            Value = l.LocationId.ToString(),
    //            Text = l.LocationName,
    //            Selected = l.LocationId == model.LocationId // KEEP SELECTED
    //        })
    //        .ToListAsync();
    //}
    private async Task LoadDropdownsAsync(DesignationViewModel model)
    {
        var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();
        var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync(model.CompanyId);


        model.Companies = await _context.CompanyMasters
            .Where(c => c.IsActive)
            .Where(c => accessibleCompanies.Contains(c.CompanyId))
            .Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName,
                Selected = c.CompanyId == model.CompanyId
            })
            .ToListAsync();


        model.Locations = await _context.LocationMasters
            .Where(l => l.IsActive)
            .Where(l => accessibleLocations.Contains(l.LocationId))
            .Select(l => new SelectListItem
            {
                Value = l.LocationId.ToString(),
                Text = l.LocationName,
                Selected = l.LocationId == model.LocationId
            })
            .ToListAsync();
    }

    // DELETE
    [HttpPost]
    public IActionResult DeleteDesignation(int id)
    {
        try
        {
            var des = _context.DesignationMasters.Find(id);
            if (des == null)
            {
                return Json(new { success = false, message = "Designation not found." });
            }

            _context.DesignationMasters.Remove(des);
            _context.SaveChanges();

            return Json(new { success = true });
        }
        catch (DbUpdateException)
        {
            // FK constraint error
            return Json(new
            {
                success = false,
                message = "This designation is already in use and cannot be deleted."
            });
        }
        catch (Exception)
        {
            return Json(new
            {
                success = false,
                message = "Unexpected error occurred while deleting."
            });
        }
    }
    private int GetLoggedInUserId()
    {
        // If using Claims-based login
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId");

        if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            return userId;

        // fallback (admin / testing)
        return 1;
    }



}
