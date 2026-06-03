using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class BehavioralTemplateController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly UserAccessHelper _userAccess;

    public BehavioralTemplateController(HRMSDbContext context, UserAccessHelper userAccess)
    {
        _context = context;
        _userAccess = userAccess;
    }

    // ================= INDEX =================
    public async Task<IActionResult> Index()
    {
        var companies = await _userAccess.GetAccessibleCompaniesAsync();
        var locations = await _userAccess.GetAccessibleLocationsAsync();

        var data = await _context.BehavioralTemplate
            .Include(x => x.Company)
            .Include(x => x.Location)
            .Where(x => companies.Contains(x.Ref_CompanyId))
            .Where(x => locations.Contains(x.Ref_LocationId))
            .OrderBy(x => x.SrNo)
            .ToListAsync();

        // Quarter dropdown
        ViewBag.QuarterList = await _context.KRAPeriod
            .Select(x => new SelectListItem
            {
                Value = x.Year + " - " + x.PeriodTitle,
                Text = x.Year + " - " + x.PeriodTitle
            }).ToListAsync();

        // Company dropdown (UserAccess)
        ViewBag.CompanyList = await _context.CompanyMasters
            .Where(c => c.IsActive && companies.Contains(c.CompanyId))
            .Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName
            }).ToListAsync();

        // Location dropdown (UserAccess)
        ViewBag.LocationList = await _context.LocationMasters
            .Where(l => l.IsActive && locations.Contains(l.LocationId))
            .Select(l => new SelectListItem
            {
                Value = l.LocationId.ToString(),
                Text = l.LocationName
            }).ToListAsync();

        return View(data);
    }

    // ================= SAVE =================
    [HttpPost]
    public async Task<IActionResult> Save([FromBody] List<BehavioralTemplate> model)
    {
        int userId = GetUserId();
        int sr = 1;

        foreach (var item in model)
        {
            if (item.Id > 0)
            {
                var existing = await _context.BehavioralTemplate.FindAsync(item.Id);

                existing.SrNo = sr++;
                existing.Title = item.Title;
                existing.Description = item.Description;
                existing.Quarter = item.Quarter;
                existing.Ref_CompanyId = item.Ref_CompanyId;
                existing.Ref_LocationId = item.Ref_LocationId;

                existing.ModifiedBy = userId;
                existing.ModifiedDate = DateTime.Now;
            }
            else
            {
                item.SrNo = sr++;
                item.CreatedBy = userId;
                item.CreatedDate = DateTime.Now;

                _context.BehavioralTemplate.Add(item);
            }
        }

        await _context.SaveChangesAsync();
        return Json(new { success = true });
    }

    // ================= GET LOCATION (DEPENDENT) =================
    public async Task<IActionResult> GetLocations(int companyId)
    {
        var locations = await _context.LocationMasters
            .Where(l => l.IsActive && l.Ref_CompanyId == companyId)
            .Select(l => new
            {
                value = l.LocationId,
                text = l.LocationName
            }).ToListAsync();

        return Json(locations);
    }

    private int GetUserId()
    {
        var claim = User.Claims.FirstOrDefault(x => x.Type == "UserId");
        if (claim != null) return int.Parse(claim.Value);

        return 1;
    }
}