
//using HRMS2.Data;
//using HRMS2.Models;
//using HRMS2.ViewComponents;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using Microsoft.EntityFrameworkCore;
//using System.Threading.Tasks;

//namespace HRMS2.Controllers
//{
//    public class LookupController : Controller
//    {
//        private readonly HRMSDbContext _context;




//        private readonly PermissionHelper _permissionHelper;

//        public LookupController(HRMSDbContext context, PermissionHelper permissionHelper)
//        {
//            _context = context;
//            _permissionHelper = permissionHelper;
//        }
//        public async Task<IActionResult> List()
//        {

//            var pageId = await _context.Pages
//                .Where(p => p.PageName == "Lookup Master")
//                .Select(p => p.PageID)
//                .FirstOrDefaultAsync();

//            if (pageId == Guid.Empty)
//            {
//                return NotFound("Page not found in database.");
//            }


//            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
//            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
//            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
//            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
//            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
//            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

//            if (canNoAccess)
//            {
//                return RedirectToAction("AccessDenied", "Login");
//            }


//            if (canFullAccess)
//            {
//                canView = canAdd = canEdit = canDelete = true;
//            }


//            var lookups = canView
//                ? await _context.Lookups
//                    .Include(l => l.Company)
//                    .Include(l => l.Location)
//                    .OrderBy(l => l.LookupName)
//                    .ToListAsync()
//                : new List<Lookup>();


//            ViewBag.CanAdd = canAdd;
//            ViewBag.CanEdit = canEdit;
//            ViewBag.CanDelete = canDelete;
//            ViewBag.CanView = canView;

//            return View(lookups);
//        }


//        [HttpGet]
//        public IActionResult Create()
//        {
//            BindCompanies();
//            ViewBag.Locations = new List<SelectListItem>();

//            var model = new Lookup
//            {
//                LookupCode = GenerateLookupCode(),
//                Status = true
//            };

//            return View(model);
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public IActionResult Create(Lookup model)
//        {
//            if (ModelState.IsValid)
//            {
//                model.Status = Request.Form.Keys.Contains("Status");

//                var loggedInUsername = User.Identity?.Name;
//                var loggedInUser = _context.Users.FirstOrDefault(u => u.Username == loggedInUsername);
//                if (loggedInUser == null)
//                {
//                    TempData["ErrorMessage"] = "User not found. Please log in again.";
//                    return RedirectToAction("Login", "Account");
//                }

//                model.EntryBy = loggedInUser.RoleId.ToString();
//                model.EntryDate = DateTime.Now;

//                _context.Lookups.Add(model);
//                _context.SaveChanges();

//                TempData["SuccessMessage"] = "Lookup created successfully!";
//                return RedirectToAction("List");
//            }

//            BindCompanies(model.RefCmp);
//            BindLocations(model.RefCmp, ViewBag.SelectedLocation);
//            return View(model);
//        }


//        [HttpGet]
//        public IActionResult Edit(int id)
//        {
//            var lookup = _context.Lookups.FirstOrDefault(l => l.id == id);
//            if (lookup == null)
//                return NotFound();

//            // Bind companies and locations with selected values
//            BindCompanies(lookup.RefCmp);
//            BindLocations(lookup.RefCmp, lookup.RefLocation); // <-- FIXED HERE

//            return View(lookup);
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public IActionResult Edit(Lookup model)
//        {
//            if (ModelState.IsValid)
//            {
//                var existing = _context.Lookups.FirstOrDefault(l => l.id == model.id);
//                if (existing == null)
//                    return NotFound();

//                var loggedInUsername = User.Identity?.Name;
//                var loggedInUser = _context.Users.FirstOrDefault(u => u.Username == loggedInUsername);
//                if (loggedInUser == null)
//                {
//                    TempData["ErrorMessage"] = "User not found. Please log in again.";
//                    return RedirectToAction("Login", "Account");
//                }

//                // Update fields
//                existing.LookupName = model.LookupName;
//                existing.RefCmp = model.RefCmp;
//                existing.SortOrder = model.SortOrder;
//                existing.Status = Request.Form.Keys.Contains("Status");
//                existing.ModifiedBy = loggedInUser.RoleId.ToString();
//                existing.ModifiedDate = DateTime.Now;

//                _context.Lookups.Update(existing);
//                _context.SaveChanges();

//                TempData["SuccessMessage"] = "Lookup updated successfully!";
//                return RedirectToAction("List");
//            }

//            BindCompanies(model.RefCmp);
//            BindLocations(model.RefCmp, ViewBag.SelectedLocation);
//            return View(model);
//        }


//        [HttpPost]
//        public IActionResult Delete(int id)
//        {
//            var lookup = _context.Lookups.FirstOrDefault(l => l.id == id);
//            if (lookup == null)
//                return Json(new { success = false, message = "Lookup not found" });

//            _context.Lookups.Remove(lookup);
//            _context.SaveChanges();

//            return Json(new { success = true, message = "Lookup deleted successfully!" });
//        }


//        [HttpGet]
//        public JsonResult GetLocationsByCompany(int companyId)
//        {
//            var locations = _context.LocationMasters
//                .Where(l => l.Ref_CompanyId == companyId && l.IsActive)
//                .Select(l => new
//                {
//                    locationId = l.LocationId,
//                    locationName = l.LocationName
//                }).ToList();

//            return Json(locations);
//        }


//        private void BindCompanies(int? selectedCompanyId = null)
//        {
//            ViewBag.Companies = _context.CompanyMasters
//                .Where(c => c.IsActive)
//                .Select(c => new SelectListItem
//                {
//                    Value = c.CompanyId.ToString(),
//                    Text = c.CompanyName,
//                    Selected = selectedCompanyId != null && c.CompanyId == selectedCompanyId
//                }).ToList();
//        }

//        private void BindLocations(int? selectedCompanyId = null, int? selectedLocationId = null)
//        {
//            ViewBag.Locations = _context.LocationMasters
//                .Where(l => l.IsActive && (selectedCompanyId == null || l.Ref_CompanyId == selectedCompanyId))
//                .Select(l => new SelectListItem
//                {
//                    Value = l.LocationId.ToString(),
//                    Text = l.LocationName,
//                    Selected = selectedLocationId != null && l.LocationId == selectedLocationId
//                })
//                .ToList();
//        }


//        private string GenerateLookupCode()
//        {
//            var lastLookup = _context.Lookups
//                .OrderByDescending(l => l.id)
//                .FirstOrDefault();

//            int nextNumber = 1;
//            if (lastLookup != null)
//            {
//                string lastCode = lastLookup.LookupCode;
//                if (!string.IsNullOrEmpty(lastCode) && lastCode.Length > 3)
//                {
//                    string numericPart = lastCode.Substring(3);
//                    if (int.TryParse(numericPart, out int num))
//                        nextNumber = num + 1;
//                }
//            }

//            return $"LKP{nextNumber:D4}";
//        }
//    }
//}


using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class LookupController : Controller
    {
        private readonly HRMSDbContext _context;




        private readonly PermissionHelper _permissionHelper;

        public LookupController(HRMSDbContext context, PermissionHelper permissionHelper)
        {
            _context = context;
            _permissionHelper = permissionHelper;
        }
        public async Task<IActionResult> List()
        {

            var pageId = await _context.Pages
                .Where(p => p.PageName == "Lookup Master")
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

            if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }


            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = true;
            }


            var lookups = canView
       ? await _context.Lookups
           .Include(l => l.Company)
           .Include(l => l.Location)
           .Include(l => l.Country)  
           .OrderBy(l => l.LookupName)
           .ToListAsync()
       : new List<Lookup>();


            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;

            return View(lookups);
        }


        [HttpGet]
        public IActionResult Create()
        {
            BindCompanies();
            ViewBag.Locations = new List<SelectListItem>();
            BindCountries();
            var model = new Lookup
            {
                LookupCode = GenerateLookupCode(),
                Status = true
            };

            return View(model);
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public IActionResult Create(Lookup model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        model.Status = Request.Form.Keys.Contains("Status");

        //        var loggedInUsername = User.Identity?.Name;
        //        var loggedInUser = _context.Users.FirstOrDefault(u => u.Username == loggedInUsername);
        //        if (loggedInUser == null)
        //        {
        //            TempData["ErrorMessage"] = "User not found. Please log in again.";
        //            return RedirectToAction("Login", "Account");
        //        }

        //        model.EntryBy = loggedInUser.RoleId.ToString();
        //        model.EntryDate = DateTime.Now;

        //        _context.Lookups.Add(model);
        //        _context.SaveChanges();

        //        TempData["SuccessMessage"] = "Lookup created successfully!";
        //        return RedirectToAction("List");
        //    }
        //    BindCountries(model.CountryId);
        //    BindCompanies(model.RefCmp);
        //    BindLocations(model.RefCmp, ViewBag.SelectedLocation);
        //    return View(model);
        //}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Lookup model, string action)
        {
            if (ModelState.IsValid)
            {
                model.Status = Request.Form.Keys.Contains("Status");

                var loggedInUsername = User.Identity?.Name;
                var loggedInUser = _context.Users.FirstOrDefault(u => u.Username == loggedInUsername);
                if (loggedInUser == null)
                {
                    TempData["ErrorMessage"] = "User not found. Please log in again.";
                    return RedirectToAction("Login", "Account");
                }

                model.EntryBy = loggedInUser.RoleId.ToString();
                model.EntryDate = DateTime.Now;

                _context.Lookups.Add(model);
                _context.SaveChanges();

                TempData["SuccessMessage"] = "Lookup created successfully!";

                if (action == "save_addmore")
                {
                    // Stay on Create page and reset form
                    ModelState.Clear();
                    return RedirectToAction("Create");
                }
                else
                {
                    // Redirect to list page
                    return RedirectToAction("List");
                }
            }

            // If validation fails, rebind dropdowns
            BindCountries(model.CountryId);
            BindCompanies(model.RefCmp);
            BindLocations(model.RefCmp, ViewBag.SelectedLocation);

            return View(model);
        }


        [HttpGet]
        public IActionResult Edit(int id)
        {
            var lookup = _context.Lookups.FirstOrDefault(l => l.id == id);
            if (lookup == null)
                return NotFound();

            // Bind companies and locations with selected values

            BindCompanies(lookup.RefCmp);
            BindCountries(lookup.CountryId);

            BindLocations(lookup.RefCmp, lookup.RefLocation); // <-- FIXED HERE

            return View(lookup);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Lookup model)
        {
            if (ModelState.IsValid)
            {
                var existing = _context.Lookups.FirstOrDefault(l => l.id == model.id);
                if (existing == null)
                    return NotFound();

                var loggedInUsername = User.Identity?.Name;
                var loggedInUser = _context.Users.FirstOrDefault(u => u.Username == loggedInUsername);
                if (loggedInUser == null)
                {
                    TempData["ErrorMessage"] = "User not found. Please log in again.";
                    return RedirectToAction("Login", "Account");
                }

                // Update fields
                existing.LookupName = model.LookupName;
                existing.RefCmp = model.RefCmp;
                existing.RefLocation = model.RefLocation;
                existing.CountryId = model.CountryId;
                existing.SortOrder = model.SortOrder;
                existing.Status = model.Status; // <-- let model binding supply true/false

                existing.ModifiedBy = loggedInUser.RoleId.ToString();
                existing.ModifiedDate = DateTime.Now;

                _context.Lookups.Update(existing);
                _context.SaveChanges();

                TempData["SuccessMessage"] = "Lookup updated successfully!";
                return RedirectToAction("List");
            }

            BindCompanies(model.RefCmp);
            BindCountries(model.CountryId);
            BindLocations(model.RefCmp, ViewBag.SelectedLocation);
            return View(model);
        }


        [HttpPost]
        public IActionResult Delete(int id)
        {
            var lookup = _context.Lookups.FirstOrDefault(l => l.id == id);
            if (lookup == null)
                return Json(new { success = false, message = "Lookup not found" });

            _context.Lookups.Remove(lookup);
            _context.SaveChanges();

            return Json(new { success = true, message = "Lookup deleted successfully!" });
        }


        [HttpGet]
        public JsonResult GetLocationsByCompany(int companyId)
        {
            var locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == companyId && l.IsActive)
                .Select(l => new
                {
                    locationId = l.LocationId,
                    locationName = l.LocationName
                }).ToList();

            return Json(locations);
        }


        private void BindCompanies(int? selectedCompanyId = null)
        {
            ViewBag.Companies = _context.CompanyMasters
                .Where(c => c.IsActive)
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName,
                    Selected = selectedCompanyId != null && c.CompanyId == selectedCompanyId
                }).ToList();
        }

        private void BindLocations(int? selectedCompanyId = null, int? selectedLocationId = null)
        {
            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.IsActive && (selectedCompanyId == null || l.Ref_CompanyId == selectedCompanyId))
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = selectedLocationId != null && l.LocationId == selectedLocationId
                })
                .ToList();
        }
        private void BindCountries(int? selectedCountryId = null)
        {
            ViewBag.Countries = _context.Countries
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name,
                    Selected = selectedCountryId != null && c.Id == selectedCountryId
                })
                .ToList();
        }


        private string GenerateLookupCode()
        {
            var lastLookup = _context.Lookups
                .OrderByDescending(l => l.id)
                .FirstOrDefault();

            int nextNumber = 1;
            if (lastLookup != null)
            {
                string lastCode = lastLookup.LookupCode;
                if (!string.IsNullOrEmpty(lastCode) && lastCode.Length > 3)
                {
                    string numericPart = lastCode.Substring(3);
                    if (int.TryParse(numericPart, out int num))
                        nextNumber = num + 1;
                }
            }

            return $"LKP{nextNumber:D4}";
        }
    }
}

