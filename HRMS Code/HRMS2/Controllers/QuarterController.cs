using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class QuarterController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly PermissionHelper _permissionHelper;
    private readonly UserAccessHelper _userAccess;

    public QuarterController(
        HRMSDbContext context,
        PermissionHelper permissionHelper,
        UserAccessHelper userAccess)
    {
        _context = context;
        _permissionHelper = permissionHelper;
        _userAccess = userAccess;
    }

    public async Task<IActionResult> List()
    {
        var pageId = await _context.Pages
            .Where(p => p.PageName == "Quarter")
            .Select(p => p.PageID)
            .FirstOrDefaultAsync();

        if (pageId == Guid.Empty)
            return NotFound("Page not found");

        var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);

        if (!canView)
            return RedirectToAction("AccessDenied", "Login");

        var companies = await _userAccess.GetAccessibleCompaniesAsync();
        var locations = await _userAccess.GetAccessibleLocationsAsync();

        var data = await _context.KRAPeriod
            .Where(x => companies.Contains(x.Ref_CompanyId))
            .Where(x => locations.Contains(x.Ref_LocationId))
            .Include(x => x.Company)
            .Include(x => x.Location)
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return View(data);
    }

    public async Task<IActionResult> Index(int? id)
    {
        KRAPeriod model = new KRAPeriod();

        var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();

        // ✅ FIRST load edit data
        if (id.HasValue)
        {
            model = await _context.KRAPeriod.FindAsync(id.Value);
            if (model == null)
                return NotFound();
        }

        //  THEN load locations based on selected company
        List<int> accessibleLocations = new List<int>();

        if (model.Ref_CompanyId > 0)
        {
            accessibleLocations = await _userAccess.GetAccessibleLocationsAsync(model.Ref_CompanyId);
        }

        // COMPANY DROPDOWN
        ViewBag.CompanyList = await _context.CompanyMasters
            .Where(c => c.IsActive && accessibleCompanies.Contains(c.CompanyId))
            .Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName,
                Selected = c.CompanyId == model.Ref_CompanyId
            }).ToListAsync();

        // LOCATION DROPDOWN
        ViewBag.LocationList = accessibleLocations.Any()
            ? await _context.LocationMasters
                .Where(l => l.IsActive && accessibleLocations.Contains(l.LocationId))
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = l.LocationId == model.Ref_LocationId
                }).ToListAsync()
            : new List<SelectListItem>();

        // YEAR DROPDOWN
        ViewBag.YearList = Enumerable.Range(DateTime.Now.Year - 5, 10)
            .Select(y => new SelectListItem
            {
                Value = y.ToString(),
                Text = y.ToString(),
                Selected = model.Year == y
            }).ToList();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(KRAPeriod model)
    {
        // ================= VALIDATION =================
        if (model.PeriodStartDate.HasValue && model.PeriodEndDate.HasValue &&
            model.PeriodEndDate < model.PeriodStartDate)
        {
            ModelState.AddModelError("PeriodEndDate", "End Date must be greater than Start Date");
        }

        if (model.KRAStartDate.HasValue && model.KRAEndDate.HasValue &&
            model.KRAEndDate < model.KRAStartDate)
        {
            ModelState.AddModelError("KRAEndDate", "KRA End must be greater than Start");
        }

        var exists = await _context.KRAPeriod
            .AnyAsync(x => x.Year == model.Year
                        && x.PeriodTitle == model.PeriodTitle
                        && x.Ref_CompanyId == model.Ref_CompanyId
                        && x.Ref_LocationId == model.Ref_LocationId
                        && x.Id != model.Id);

        if (exists)
        {
            ModelState.AddModelError("", "This KRA Period already exists.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdowns(model);
            return View(model);
        }

        // ================= UPDATE =================
        if (model.Id > 0)
        {
            var existing = await _context.KRAPeriod.FindAsync(model.Id);

            if (existing == null)
                return NotFound();

            existing.Ref_CompanyId = model.Ref_CompanyId;
            existing.Ref_LocationId = model.Ref_LocationId;
            existing.Year = model.Year;
            existing.PeriodTitle = model.PeriodTitle;
            existing.PeriodStartDate = model.PeriodStartDate;
            existing.PeriodEndDate = model.PeriodEndDate;
            existing.KRAStartDate = model.KRAStartDate;
            existing.KRAEndDate = model.KRAEndDate;
            existing.ReviewStartDate = model.ReviewStartDate;
            existing.ReviewEndDate = model.ReviewEndDate;
            existing.MaxKRA = model.MaxKRA;
            existing.Status = model.Status;

            existing.ModifiedDate = DateTime.Now;
            existing.ModifiedBy = GetLoggedInUserId();
        }
        else
        {
            model.CreatedDate = DateTime.Now;
            model.CreatedBy = GetLoggedInUserId();

            _context.KRAPeriod.Add(model);
        }

        await _context.SaveChangesAsync();

        return RedirectToAction("List");
    }



    public async Task<IActionResult> GetLocations(int companyId)
    {
        var locations = await _context.LocationMasters
            .Where(l => l.IsActive && l.Ref_CompanyId == companyId) 
            .Select(l => new SelectListItem
            {
                Value = l.LocationId.ToString(),
                Text = l.LocationName
            })
            .ToListAsync();

        return Json(locations);
    }
    private string GetLoggedInUserId()
    {
        var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "UserId");

        if (userIdClaim != null)
            return userIdClaim.Value;

        // fallback (IMPORTANT)
        return HttpContext.Session.GetString("UserId") ?? "1";
    }
    private async Task LoadDropdowns(KRAPeriod model)
    {
        var companies = await _userAccess.GetAccessibleCompaniesAsync();
        List<int> locations = new List<int>();

        if (model.Ref_CompanyId > 0)
        {
            locations = await _userAccess.GetAccessibleLocationsAsync(model.Ref_CompanyId);
        }
        ViewBag.CompanyList = await _context.CompanyMasters
            .Where(c => c.IsActive && companies.Contains(c.CompanyId))
            .Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName,
                Selected = c.CompanyId == model.Ref_CompanyId
            }).ToListAsync();

        ViewBag.LocationList = locations.Any()
            ? await _context.LocationMasters
                .Where(l => l.IsActive && locations.Contains(l.LocationId))
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = l.LocationId == model.Ref_LocationId
                }).ToListAsync()
            : new List<SelectListItem>();

        ViewBag.YearList = Enumerable.Range(DateTime.Now.Year - 5, 10)
            .Select(y => new SelectListItem
            {
                Value = y.ToString(),
                Text = y.ToString(),
                Selected = model.Year == y
            }).ToList();
    }
}