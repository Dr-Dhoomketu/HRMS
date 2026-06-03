using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    public class HolidayController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccess;

        public HolidayController(PermissionHelper permissionHelper, HRMSDbContext context, UserAccessHelper userAccess)
        {
            _permissionHelper = permissionHelper;
            _context = context;
            _userAccess = userAccess;
        }

        //[HttpGet]
        //public async Task<IActionResult> Index()
        //{
        //    var holidays = await _context.HolidayMasters.ToListAsync();
        //    return View(holidays);
        //}

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Holiday") 
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
            }

            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);
            var canMasking = await _permissionHelper.HasPermissionAsync(pageId, 7);

            if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = canMasking = true;
            }

            //var holidays = canView
            //    ? await _context.HolidayMasters.ToListAsync()
            //    : new List<HolidayMaster>();

            //ViewBag.CanAdd = canAdd;
            //ViewBag.CanEdit = canEdit;
            //ViewBag.CanDelete = canDelete;
            //ViewBag.CanView = canView;
            //ViewBag.CanMasking = canMasking;

            //return View(holidays);

            var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();
            var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync();

            var holidaysQuery = _context.HolidayMasters
                .Include(h => h.Company)
                .Include(h => h.Location)
                .Where(h => accessibleCompanies.Contains(h.Ref_CompanyId));

            var holidays = canView
                ? await holidaysQuery.ToListAsync()
                : new List<HolidayMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(holidays);
        }

        [HttpGet]
        public JsonResult GetLocationsByCompany(int companyId)
        {
            var locations = _context.LocationMasters
                                    .Where(l => l.Ref_CompanyId == companyId && l.IsActive == true)
                                    .Select(l => new { l.LocationId, l.LocationName })
                                    .ToList();

            return Json(locations);
        }


        [HttpGet]
        public IActionResult Create()
        {

            ViewBag.Corporates = _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefault();

            if (ViewBag.Corporates != null)
            {
                int corporateid = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName
                    })
                    .ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(HolidayMaster holiday)
        {
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            int userId = userIdClaim != null ? Convert.ToInt32(userIdClaim.Value) : 0;

            if (ModelState.IsValid)
            {
                holiday.CreatedBy = userId;
                holiday.CreatedDate = DateTime.Now;

                _context.Add(holiday);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Holiday saved successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(holiday);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            ViewBag.Corporates = _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefault();

            if (ViewBag.Corporates != null)
            {
                int corporateid = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName
                    })
                    .ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            var holiday = await _context.HolidayMasters.FindAsync(id);
            if (holiday == null)
                return NotFound();

            // --- Location dropdown ---
            ViewBag.Locations = await _context.LocationMasters
                .Where(l => l.Ref_CompanyId == holiday.Ref_CompanyId && l.IsActive)
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName
                })
                .ToListAsync();

            return View(holiday);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, HolidayMaster holiday)
        {
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            int userId = userIdClaim != null ? Convert.ToInt32(userIdClaim.Value) : 0;

            if (id != holiday.HolidayId)  
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    holiday.ModifiedBy = userId;
                    holiday.ModifiedDate = DateTime.Now;
                    _context.Update(holiday);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Holiday updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.HolidayMasters.Any(e => e.HolidayId == holiday.HolidayId))
                        return NotFound();
                    else
                        throw;
                }
            }
            return View(holiday);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var holiday = await _context.HolidayMasters.FindAsync(id);
            if (holiday != null)
            {
                _context.HolidayMasters.Remove(holiday);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Holiday deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
