
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class WeekController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly PermissionHelper _permissionHelper;
        private readonly UserAccessHelper _userAccessHelper;


        public WeekController(
            HRMSDbContext context,
            PermissionHelper permissionHelper,
            UserAccessHelper userAccessHelper)
        {
            _context = context;
            _permissionHelper = permissionHelper;
            _userAccessHelper = userAccessHelper;


        }


        public async Task<IActionResult> List()
        {
            var pageId = await GetPageId("WeekOff");
            var p = await GetPermissionSet(pageId);

            if (p.NoAccess)
                return RedirectToAction("AccessDenied", "Login");

            ViewBag.CanAdd = p.Add;
            ViewBag.CanEdit = p.Edit;
            ViewBag.CanDelete = p.Delete;
            ViewBag.CanView = p.View;

            if (!p.View)
                return View(new List<WeekOff>());

            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            if (!allowedCompanies.Any() || !allowedLocations.Any())
                return View(new List<WeekOff>());

            var list = await _context.WeekOff
                .Include(x => x.Company)
                .Include(x => x.Location)
                .Include(x => x.Category)
                .Include(x => x.Grade)
                .Where(x => allowedCompanies.Contains(x.CompanyId))
                .Where(x => allowedLocations.Contains(x.LocationId))
                .Where(x => x.Category != null && x.Category.IsActive)
                .Where(x => x.Grade == null || x.Grade.IsActive)
                .OrderByDescending(x => x.Id)
                .ToListAsync();

            return View(list);
        }


        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var pageId = await GetPageId("WeekOff");
            var p = await GetPermissionSet(pageId);
            if (!p.Add)
                return RedirectToAction("AccessDenied", "Login");

            await BindDropdowns();
            return View(new WeekOff());
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(WeekOff model)
        {
            var pageId = await GetPageId("WeekOff");
            var p = await GetPermissionSet(pageId);
            if (!p.Add)
                return RedirectToAction("AccessDenied", "Login");

            if (!ModelState.IsValid)
            {
                await BindDropdowns(model);
                return View(model);
            }

            if (model.Fromdate > model.Todate)
            {
                ModelState.AddModelError("Todate", "From Date should be less than or equal to To Date");


                await BindDropdowns(model);
                return View(model);
            }

            bool overlap = await IsOverlapping(model);
            if (overlap)
            {
                TempData["ErrorMessage"] = "Record already exists for this Company, Location, Grade, Category & Date range.";
                await BindDropdowns(model);
                return View(model);
            }

            _context.WeekOff.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Week Off Created Successfully!";
            return RedirectToAction("List");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var pageId = await GetPageId("WeekOff");
            var p = await GetPermissionSet(pageId);
            if (!p.Edit)
                return RedirectToAction("AccessDenied", "Login");

            var model = await _context.WeekOff.FindAsync(id);
            if (model == null)
                return NotFound();

            await BindDropdowns(model);
            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(WeekOff model)
        {
            var pageId = await GetPageId("WeekOff");
            var p = await GetPermissionSet(pageId);
            if (!p.Edit)
                return RedirectToAction("AccessDenied", "Login");

            if (!ModelState.IsValid)
            {
                await BindDropdowns(model);
                return View(model);
            }

            if (model.Fromdate > model.Todate)
            {
                ModelState.AddModelError("Todate", "From Date should be less than or equal to To Date");

                await BindDropdowns(model);
                return View(model);
            }

            bool overlap = await IsOverlapping(model, true);
            if (overlap)
            {
                TempData["ErrorMessage"] = "Overlapping record found.";
                await BindDropdowns(model);
                return View(model);
            }

            _context.Update(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Updated Successfully!";
            return RedirectToAction("List");
        }




        private async Task<bool> IsOverlapping(WeekOff model, bool isEdit = false)
        {
            return await _context.WeekOff.AnyAsync(w =>
                w.CompanyId == model.CompanyId &&
                w.LocationId == model.LocationId &&
                w.CategoryId == model.CategoryId &&

                // Grade logic
                (
                    (model.GradeId == null && w.GradeId == null) ||
                    (model.GradeId != null && w.GradeId == model.GradeId)
                ) &&

                (!isEdit || w.Id != model.Id) &&
                (
                    model.Fromdate <= w.Todate &&
                    model.Todate >= w.Fromdate
                )
            );
        }


        private async Task<Guid> GetPageId(string name)
        {
            return await _context.Pages
                .Where(p => p.PageName == name)
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();
        }

        [HttpGet]
        public async Task<JsonResult> GetCategoriesByCompanyAndLocation(int companyId, int locationId)
        {
            var data = await _context.CategoryMasters
                .Where(c => c.IsActive)
                .Where(c => c.Ref_CompanyId == companyId)
                .Where(c => c.Ref_LocationId == locationId)
                .Select(c => new
                {
                    categoryId = c.CategoryId,
                    categoryName = c.CategoryName
                })
                .ToListAsync();

            return Json(data);
        }


        private async Task<(bool View, bool Add, bool Edit, bool Delete, bool NoAccess)> GetPermissionSet(Guid pageId)
        {
            bool full = await _permissionHelper.HasPermissionAsync(pageId, 6);
            bool no = await _permissionHelper.HasPermissionAsync(pageId, 5);

            if (full)
                return (true, true, true, true, false);

            if (no)
                return (false, false, false, false, true);

            return
            (
                View: await _permissionHelper.HasPermissionAsync(pageId, 4),
                Add: await _permissionHelper.HasPermissionAsync(pageId, 1),
                Edit: await _permissionHelper.HasPermissionAsync(pageId, 3),
                Delete: await _permissionHelper.HasPermissionAsync(pageId, 2),
                NoAccess: false
            );
        }

        private async Task BindDropdowns(WeekOff? model = null)
        {
            int selectedCompanyId = model?.CompanyId ?? 0;
            int selectedLocationId = model?.LocationId ?? 0;
            int selectedCategoryId = model?.CategoryId ?? 0;
            int selectedGradeId = model?.GradeId ?? 0;


            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();

            var companies = await _context.CompanyMasters
                .Where(c => c.IsActive && allowedCompanies.Contains(c.CompanyId))
                .ToListAsync();

            ViewBag.Companies = companies.Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName,
                Selected = c.CompanyId == selectedCompanyId
            }).ToList();

            int finalCompanyId = selectedCompanyId > 0
                ? selectedCompanyId
                : (ViewBag.Companies.Count == 1
                    ? int.Parse(ViewBag.Companies[0].Value)
                    : 0);


            if (finalCompanyId > 0)
            {
                var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync(finalCompanyId);

                var locations = await _context.LocationMasters
                    .Where(l => l.IsActive)
                    .Where(l => l.Ref_CompanyId == finalCompanyId)
                    .Where(l => allowedLocations.Contains(l.LocationId))
                    .ToListAsync();

                ViewBag.Locations = locations.Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = l.LocationId == selectedLocationId
                }).ToList();
            }
            else
            {
                ViewBag.Locations = new List<SelectListItem>();
            }


            ViewBag.Categories = (finalCompanyId > 0 && selectedLocationId > 0)
                ? await _context.CategoryMasters
                    .Where(c => c.IsActive)
               .Where(g => g.Ref_CompanyId == finalCompanyId)
.Where(g => g.Ref_LocationId == selectedLocationId)

                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.CategoryName,
                        Selected = c.CategoryId == selectedCategoryId
                    })
                    .ToListAsync()
                : new List<SelectListItem>();


            ViewBag.Grades = (finalCompanyId > 0 && selectedLocationId > 0)
       ? await _context.GradeMasters
           .Where(g => g.IsActive)
           .Where(g => g.Ref_CompanyId == finalCompanyId)
           .Where(g => g.Ref_LocationId == selectedLocationId)
           .Select(g => new SelectListItem
           {
               Value = g.GradeId.ToString(),
               Text = g.GradeName,
               Selected = g.GradeId == selectedGradeId
           })
           .ToListAsync()
       : new List<SelectListItem>();

        }


        [HttpGet]
        public async Task<JsonResult> GetGradesByCompanyAndLocation(int companyId, int locationId)
        {
            var grades = await _context.GradeMasters
                .Where(g => g.IsActive)
                .Where(g => g.Ref_CompanyId == companyId)
                .Where(g => g.Ref_LocationId == locationId)
                .Select(g => new
                {
                    gradeId = g.GradeId,
                    gradeName = g.GradeName
                })
                .ToListAsync();

            return Json(grades);
        }


        [HttpGet]
        public async Task<JsonResult> GetLocationsByCompany(int companyId)
        {
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync(companyId);

            var data = await _context.LocationMasters
                .Where(l => l.IsActive && l.Ref_CompanyId == companyId)
                .Where(l => allowedLocations.Contains(l.LocationId))
                .Select(l => new
                {
                    locationId = l.LocationId,
                    locationName = l.LocationName
                })
                .ToListAsync();

            return Json(data);
        }



    }
}

