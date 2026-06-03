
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
    public class LocationController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccess;
        public LocationController(PermissionHelper permissionHelper, HRMSDbContext context, UserAccessHelper userAccess)
        {
            _permissionHelper = permissionHelper;
            _context = context;
            _userAccess = userAccess;
        }
        
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Location")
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

           

            var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();

            var locationsQuery = _context.LocationMasters
                    .Include(l => l.Company)
                    .Include(l => l.Corporate)
                    .Include(l => l.Country)
                    .Include(l => l.State)
                    .Include(l => l.City)
                    .Where(l => l.Ref_CompanyId.HasValue &&
                                accessibleCompanies.Contains(l.Ref_CompanyId.Value))
                    .OrderByDescending(x => x.LocationId);

            var locations = canView
                ? await locationsQuery.ToListAsync()
                : new List<LocationMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(locations);
        }


        private string GetLoggedInUserRoleName()
        {
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
                return "";

            int userId = Convert.ToInt32(userIdClaim.Value);

            var roleId = _context.Users
                .Where(u => u.UserID == userId)
                .Select(u => u.RoleId)
                .FirstOrDefault();

            if (roleId == null)
                return "";

            var roleName = _context.Roles
                .Where(r => r.RoleID == roleId)
                .Select(r => r.RoleName)
                .FirstOrDefault();

            return roleName ?? "";
        }
        [HttpGet]
        public IActionResult CreateLocation()
        {
            ViewBag.RoleName = GetLoggedInUserRoleName();    // <── ADD THIS

            var lastcode = _context.LocationMasters
                .OrderByDescending(x => x.LocationId)
                .Select(x => x.LocationCode)
                .FirstOrDefault();

            string newCode = "LOC0001";
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "LOC" + (num + 1).ToString("D4");
            }
            ViewBag.NewLocationCode = newCode;

            ViewBag.Corporates = _context.CorporateMasters
                                        .Where(c => c.IsActive)
                                        .FirstOrDefault();

            if (ViewBag.Corporates != null)
            {
                int corporateId = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateId && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName
                    }).ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            ViewBag.Countries = _context.Countries
                    .Select(c => new { c.Id, c.Name })
                    .AsEnumerable().DistinctBy(c => c.Name)
                    .ToList();

            return View();
        }
        [HttpPost]
        public IActionResult CreateLocation(LocationMaster locationMaster)
        {
            string roleName = GetLoggedInUserRoleName();   // <── Add this

            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            int userId = userIdClaim != null ? Convert.ToInt32(userIdClaim.Value) : 0;

            try
            {
                // Only SuperAdmin can set IsGlobal
                if (roleName != "Super Admin")
                    locationMaster.IsGlobal = false;

                // Validate single global location
                if (locationMaster.IsGlobal)
                {
                    int companyId = locationMaster.Ref_CompanyId ?? 0;

                    if (IsAnotherGlobalLocationExist(companyId, 0))   // FIX HERE
                    {
                        ModelState.AddModelError("IsGlobal", "Only one location can be marked as Global for this company.");
                    }
                }

                if (ModelState.IsValid)
                {
                    locationMaster.CreatedDate = DateTime.Now;
                    locationMaster.CreatedBy = userId;

                    _context.LocationMasters.Add(locationMaster);
                    _context.SaveChanges();

                    TempData["LocationSuccessMessage"] = "Location saved successfully!";
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ViewBag.Errors = new List<string> { ex.Message };
            }

            LoadDropdownsForCreate();
            ViewBag.RoleName = roleName;

            return View(locationMaster);
        }


        [HttpGet]
        public IActionResult Edit(int id)
        {
            ViewBag.RoleName = GetLoggedInUserRoleName();    // <── ADD THIS

            //var location = _context.LocationMasters.Find(id);
            var location = _context.LocationMasters
                            .Include(c => c.Company)
                            .Include(c => c.Corporate)
                           .Include(c => c.Country)
                           .Include(c => c.State)
                           .Include(c => c.City)
                           .FirstOrDefault(c => c.LocationId == id);
            if (location == null)
            {
                return NotFound();
            }

            ViewBag.Corporates = _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefault();


            // Company list for that corporate
            var companies = _context.CompanyMasters
                .Where(c => c.Ref_CorporateId == location.Ref_CorporateId && c.IsActive)
                .Select(c => new { c.CompanyId, c.CompanyName })
                .ToList();

            // Send with selected company id
            ViewBag.Companies = new SelectList(companies, "CompanyId", "CompanyName", location.Ref_CompanyId);

            //ViewBag.Countries = new SelectList(_context.Countries.AsEnumerable().DistinctBy(c => c.Name), "Id", "Name", location.CountryId);
            //ViewBag.States = new SelectList(_context.States, "Id", "Name", location.StateId);
            //ViewBag.Cities = new SelectList(_context.Cities, "Id", "Name", location.CityId);

            ViewBag.Countries = new SelectList(
                _context.Countries
                    .Select(c => new { c.Id, c.Name })
                    .Distinct()
                    .ToList(),
                "Id", "Name", location.CountryId);

            ViewBag.States = new SelectList(
                _context.States
                    .Where(s => s.CountryId == location.CountryId)
                    .Select(s => new { s.Id, s.Name })
                    .ToList(),
                "Id", "Name", location.StateId);

            ViewBag.Cities = new SelectList(
                _context.Cities
                    .Where(c => c.StateId == location.StateId)
                    .Select(c => new { c.Id, c.Name })
                    .ToList(),
                "Id", "Name", location.CityId);
            return View(location);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLocation(LocationMaster location)
        {
            string roleName = GetLoggedInUserRoleName();

            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            int userId = userIdClaim != null ? Convert.ToInt32(userIdClaim.Value) : 0;

            if (location.LocationId == 0)
                return NotFound();

            // Only SuperAdmin can modify IsGlobal
            if (roleName != "Super Admin")
            {
                location.IsGlobal = _context.LocationMasters
                    .Where(x => x.LocationId == location.LocationId)
                    .Select(x => x.IsGlobal)
                    .FirstOrDefault();
            }
            else
            {
                if (location.IsGlobal)
                {
                    int companyId = location.Ref_CompanyId ?? 0;

                    if (IsAnotherGlobalLocationExist(companyId, location.LocationId))
                    {
                        ModelState.AddModelError("IsGlobal", "Only one location can be marked as Global for this company.");
                    }
                }
            }

            if (ModelState.IsValid)
            {
                location.ModifiedDate = DateTime.Now;
                location.ModifiedBy = userId;

                _context.Update(location);
                await _context.SaveChangesAsync();

                TempData["LocationSuccessMessage"] = "Location updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            LoadDropdownsForEdit(location);
            ViewBag.RoleName = roleName;
            return View("Edit", location);
        }


      

        [HttpGet]
        public JsonResult GetStates(int countryId)
        {
            var states = _context.States
                        .Where(s => s.CountryId == countryId)
                        .Select(s => new { s.Id, s.Name })
                        .ToList();

            return Json(states);
        }

        [HttpGet]
        public JsonResult GetCities(int stateId)
        {
            var cities = _context.Cities
                        .Where(c => c.StateId == stateId)
                        .Select(c => new { c.Id, c.Name })
                        .ToList();

            return Json(cities);
        }

   
        private bool IsAnotherGlobalLocationExist(int companyId, int currentLocationId)
        {
            return _context.LocationMasters
                .Any(x =>
                    x.Ref_CompanyId == companyId &&
                    x.LocationId != currentLocationId &&
                    x.IsGlobal == true
                );
        }

        private void LoadDropdownsForEdit(LocationMaster location)
        {
            ViewBag.Corporates = _context.CorporateMasters
                                        .Where(c => c.IsActive)
                                        .FirstOrDefault();

            ViewBag.Companies = new SelectList(
                _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == location.Ref_CorporateId && c.IsActive)
                    .ToList(),
                "CompanyId",
                "CompanyName",
                location.Ref_CompanyId
            );

            ViewBag.Countries = new SelectList(
                _context.Countries.AsEnumerable().DistinctBy(c => c.Name),
                "Id",
                "Name",
                location.CountryId
            );

            ViewBag.States = new SelectList(
                _context.States
                    .Where(s => s.CountryId == location.CountryId)
                    .ToList(),
                "Id",
                "Name",
                location.StateId
            );

            ViewBag.Cities = new SelectList(
                _context.Cities
                    .Where(c => c.StateId == location.StateId)
                    .ToList(),
                "Id",
                "Name",
                location.CityId
            );
        }
        private void LoadDropdownsForCreate()
        {
            ViewBag.Corporates = _context.CorporateMasters
                                    .Where(c => c.IsActive)
                                    .FirstOrDefault();

            if (ViewBag.Corporates != null)
            {
                int corporateId = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateId && c.IsActive)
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

            ViewBag.Countries = _context.Countries
                                .Select(c => new { c.Id, c.Name }).AsEnumerable().DistinctBy(c => c.Name)
                                .ToList();
        }

    }
}
