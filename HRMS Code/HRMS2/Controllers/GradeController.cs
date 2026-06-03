
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class GradeController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly PermissionHelper _permissionHelper;
    private readonly UserAccessHelper _userAccess;
    private readonly CommonExpiryService _commonExpiryService;

    public GradeController(
        HRMSDbContext context,
        PermissionHelper permissionHelper,
        UserAccessHelper userAccess,
        CommonExpiryService commonExpiryService)
    {
        _context = context;
        _permissionHelper = permissionHelper;
        _userAccess = userAccess;
        _commonExpiryService = commonExpiryService;
    }
    public async Task<IActionResult> List()
    {
        await _commonExpiryService.AutoDeactivateAsync(
            _context.GradeMasters
                .Where(x => x.IsActive && x.ToDate != null && x.ToDate <= DateTime.Today),
            x => x.IsActive = false
        );

        var pageId = await _context.Pages
            .Where(p => p.PageName == "Grade")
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

        var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();
        var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync();

        var gradesQuery = _context.GradeMasters
            .Include(g => g.Company)
            .Include(g => g.Location)
            .Include(g => g.Designation)
            .Where(g => accessibleCompanies.Contains(g.Ref_CompanyId));


       
        var grades = canView
            ? await gradesQuery.ToListAsync()
            : new List<GradeMaster>();

        ViewBag.CanAdd = canAdd;
        ViewBag.CanEdit = canEdit;
        ViewBag.CanDelete = canDelete;
        ViewBag.CanView = canView;

        return View(grades);
    }


    //public async Task<IActionResult> List()
    //{
    //    await _commonExpiryService.AutoDeactivateAsync(
    //        _context.GradeMasters
    //            .Where(x => x.IsActive && x.ToDate != null && x.ToDate <= DateTime.Today),
    //        x => x.IsActive = false
    //    );

    //    var pageId = await _context.Pages
    //        .Where(p => p.PageName == "Grade")
    //        .Select(p => p.PageID)
    //        .FirstOrDefaultAsync();

    //    if (pageId == Guid.Empty)
    //        return NotFound("Page not found.");

    //    var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
    //    var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
    //    var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
    //    var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
    //    var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
    //    var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

    //    if (canNoAccess)
    //        return RedirectToAction("AccessDenied", "Login");

    //    if (canFullAccess)
    //        canAdd = canEdit = canDelete = canView = true;

    //    var companies = await _userAccess.GetAccessibleCompaniesAsync();
    //    var locations = await _userAccess.GetAccessibleLocationsAsync();

    //    var grades = canView
    //        ? await _context.GradeMasters
    //            .Where(g => companies.Contains(g.Ref_CompanyId))
    //            .Where(g => locations.Contains(g.Ref_LocationId))
    //            .Include(g => g.Company)
    //            .Include(g => g.Location)
    //            .Include(g => g.Designation)
    //            .ToListAsync()
    //        : new List<GradeMaster>();

    //    ViewBag.CanAdd = canAdd;
    //    ViewBag.CanEdit = canEdit;
    //    ViewBag.CanDelete = canDelete;
    //    ViewBag.CanView = canView;

    //    return View(grades);
    //}

    public async Task<IActionResult> Index(int? id)
    {
        var model = new GradeViewModel();

        if (id.HasValue)
        {
            var grade = await _context.GradeMasters.FindAsync(id.Value);
            if (grade == null) return NotFound();

            model.GradeId = grade.GradeId;
            model.CompanyId = grade.Ref_CompanyId;
            model.LocationId = grade.Ref_LocationId;
            model.Ref_DesignationId = grade.Ref_DesignationId;
            model.GradeCode = grade.GradeCode;
            model.GradeName = grade.GradeName;
            model.GradeLevel = grade.GradeLevel;
            model.IsActive = grade.IsActive;
            model.Description = grade.Description;
            model.FromDate = grade.FromDate;
            model.ToDate = grade.ToDate;
        }
        else
        {
            var lastCode = await _context.GradeMasters
                .OrderByDescending(x => x.GradeId)
                .Select(x => x.GradeCode)
                .FirstOrDefaultAsync();

            model.GradeCode = string.IsNullOrEmpty(lastCode)
                ? "GRD001"
                : $"GRD{(int.Parse(lastCode.Replace("GRD", "")) + 1):D3}";
        }

        await LoadDropdownsAsync(model);
        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(GradeViewModel model, string actionType)
    {
        ModelState.Remove("actionType");

        // Date validation
        if (model.FromDate.HasValue && model.ToDate.HasValue &&
            model.ToDate < model.FromDate)
        {
            ModelState.AddModelError("ToDate",
                "To Date must be greater than or equal to From Date.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model);
            return View(model);
        }

       
        DateTime today = DateTime.Today;

        if (model.FromDate.HasValue &&
            model.FromDate.Value.Date <= today &&
            (!model.ToDate.HasValue || model.ToDate.Value.Date >= today))
        {
            model.IsActive = true;
        }
        else
        {
            model.IsActive = false;
        }

        
        if (model.GradeId > 0)
        {
            var grade = await _context.GradeMasters.FindAsync(model.GradeId);
            if (grade == null) return NotFound();

            grade.Ref_CompanyId = model.CompanyId!.Value;
            grade.Ref_LocationId = model.LocationId!.Value;
            grade.Ref_DesignationId = model.Ref_DesignationId!.Value;
            grade.GradeName = model.GradeName;
            grade.GradeLevel = model.GradeLevel;
            grade.IsActive = model.IsActive;
            grade.Description = model.Description;
            grade.FromDate = model.FromDate;
            grade.ToDate = model.ToDate;
            grade.ModifiedBy = GetLoggedInUserId();
            grade.ModifiedDate = DateTime.Now;
        }
        else
        {
            _context.GradeMasters.Add(new GradeMaster
            {
                Ref_CompanyId = model.CompanyId!.Value,
                Ref_LocationId = model.LocationId!.Value,
                Ref_DesignationId = model.Ref_DesignationId!.Value,
                GradeCode = model.GradeCode,
                GradeName = model.GradeName,
                GradeLevel = model.GradeLevel,
                IsActive = model.IsActive,
                Description = model.Description,
                FromDate = model.FromDate,
                ToDate = model.ToDate,
                CreatedBy = GetLoggedInUserId(),
                CreatedDate = DateTime.Now
            });
        }

        await _context.SaveChangesAsync();

        if (actionType == "save_more")
            return RedirectToAction("Index");

        return RedirectToAction("List");
    }


  
    private async Task LoadDropdownsAsync(GradeViewModel model)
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

      
        model.Designations = await _context.DesignationMasters
            .Where(d => d.IsActive)
            .Where(d => accessibleCompanies.Contains(d.Ref_CompanyId))
            .Where(d => accessibleLocations.Contains(d.Ref_LocationId))
            .Join(
                _context.CompanyMasters.Where(c => c.IsActive),
                d => d.Ref_CompanyId,
                c => c.CompanyId,
                (d, c) => d
            )
            .Join(
                _context.LocationMasters.Where(l => l.IsActive),
                d => d.Ref_LocationId,
                l => l.LocationId,
                (d, l) => new SelectListItem
                {
                    Value = d.DesigId.ToString(),
                    Text = d.DesignationName
                }
            )
            .ToListAsync();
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

    // DELETE

    [HttpPost]
    public IActionResult DeleteGrade(int id)
    {
        var grade = _context.GradeMasters.Find(id);
        if (grade == null)
            return Json(new { success = false, message = "Grade not found." });

        _context.GradeMasters.Remove(grade);
        _context.SaveChanges();

        return Json(new { success = true });
    }
    private int GetLoggedInUserId()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId");

        if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            return userId;

        return 1;
    }
}
