using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class FinancialYearController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;

        public FinancialYearController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "FinancialYear")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
            }

            // Permissions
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
            //var financialYears = canView
            //      ? await (from f in _context.FinancialYearMasters
            //               join c in _context.Countries on f.CountryId equals c.CountryId
            //               join l in _context.LocationMasters on f.Ref_LocationId equals l.LocationId
            //               select new FinancialYearDto
            //               {
            //                   FinId = f.FinId,
            //                   FinancialYearName = f.FinancialYear,
            //                   StartDate = f.StartDate,
            //                   EndDate = f.EndDate,
            //                   CalendarYearStart = f.CalendarYearStart,
            //                   CalendarYearEnd = f.CalendarYearEnd,
            //                   CountryName = c.CountryName,
            //                   LocationName = l.LocationName,
            //                   IsActive = f.IsActive
            //               }).ToListAsync()
            //      : new List<FinancialYearDto>();

            var financialYears = canView
                    ? await _context.FinancialYearMasters
                        .Include(f => f.Country)
                        .Include(f => f.Location)
                        .Include(f => f.Company)
                        .Select(f => new FinancialYearDto
                        {
                            FinId = f.FinId,
                            FinancialYearName = f.FinancialYear,
                            StartDate = f.StartDate,
                            EndDate = f.EndDate,
                            CalendarYearStart = f.CalendarYearStart,
                            CalendarYearEnd = f.CalendarYearEnd,
                            CountryName = f.Country.Name,
                            LocationName = f.Location.LocationName,
                            CompanyName = f.Company != null ? f.Company.CompanyName : "",
                            IsActive = f.IsActive
                        })
                        .ToListAsync()
                    : new List<FinancialYearDto>();


            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(financialYears);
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

            ViewBag.Countries = _context.Countries.ToList();
            return View();
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(FinancialYearMaster model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        model.CreatedDate = DateTime.Now;

        //        _context.Add(model);
        //        await _context.SaveChangesAsync();
        //        TempData["SuccessMessage"] = "FinancialYear saved successfully!";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    ViewBag.Corporates = _context.CorporateMasters
        //                        .Where(c => c.IsActive)
        //                        .FirstOrDefault();

        //    if (ViewBag.Corporates != null)
        //    {
        //        int corporateid = (int)ViewBag.Corporates.CorporateId;

        //        ViewBag.Companies = _context.CompanyMasters
        //            .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
        //            .Select(c => new SelectListItem
        //            {
        //                Value = c.CompanyId.ToString(),
        //                Text = c.CompanyName
        //            })
        //            .ToList();
        //    }
        //    else
        //    {
        //        ViewBag.Companies = new List<SelectListItem>();
        //    }
        //    ViewBag.Countries = _context.Countries.ToList();
        //    return View(model);
        //}

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FinancialYearMaster model)
        {
            if (ModelState.IsValid)
            {
                if (model.IsActive)
                {
                    var activeFYs = await _context.FinancialYearMasters
                        .Where(fy =>
                            fy.Ref_CompanyId == model.Ref_CompanyId &&
                            fy.Ref_LocationId == model.Ref_LocationId &&
                            fy.IsActive)
                        .ToListAsync();

                    foreach (var fy in activeFYs)
                    {
                        fy.IsActive = false;
                        _context.Update(fy);
                    }
                }

                model.CreatedDate = DateTime.Now;
                _context.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Financial Year saved successfully!";
                return RedirectToAction(nameof(Index));
            }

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

            ViewBag.Countries = _context.Countries.ToList();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var finyear = await _context.FinancialYearMasters.FindAsync(id);
            if (finyear == null)
            {
                return NotFound();
            }

            ViewBag.Corporates = _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefault();
            if (ViewBag.Corporates != null)
            {
                int corporateid = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                        .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
                        .Select(c => new
                        {
                            c.CompanyId,
                            c.CompanyName,
                            c.CompanyCode
                        }).ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == finyear.Ref_CompanyId && l.IsActive == true)
                .ToList();

            ViewBag.Countries = _context.Countries.ToList();
            return View(finyear);
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public IActionResult Edit(FinancialYearMaster model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        var financialYear = _context.FinancialYearMasters.FirstOrDefault(f => f.FinId == model.FinId);
        //        if (financialYear == null)
        //        {
        //            return NotFound();
        //        }

        //        financialYear.FinancialYear = model.FinancialYear;
        //        financialYear.Ref_CompanyId = model.Ref_CompanyId;
        //        financialYear.Ref_LocationId = model.Ref_LocationId;
        //        financialYear.CountryId = model.CountryId;
        //        financialYear.StartDate = model.StartDate;
        //        financialYear.EndDate = model.EndDate;
        //        financialYear.CalendarYearStart = model.CalendarYearStart;
        //        financialYear.CalendarYearEnd = model.CalendarYearEnd;
        //        financialYear.IsActive = model.IsActive;
        //        financialYear.ModifiedDate = DateTime.Now;

        //        _context.Update(financialYear);
        //        _context.SaveChanges();
        //        TempData["SuccessMessage"] = "FinancialYear updated successfully!";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    ViewBag.Locations = _context.LocationMasters.ToList();
        //    ViewBag.Countries = _context.Countries.ToList();
        //    return View(model);
        //}

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, FinancialYearMaster model)
        {
            if (id != model.FinId)
                return NotFound();

            if (ModelState.IsValid)
            {
                if (model.IsActive)
                {
                    var activeFYs = await _context.FinancialYearMasters
                        .Where(fy =>
                            fy.Ref_CompanyId == model.Ref_CompanyId &&
                            fy.Ref_LocationId == model.Ref_LocationId &&
                            fy.IsActive &&
                            fy.FinId != model.FinId) 
                        .ToListAsync();

                    foreach (var fy in activeFYs)
                    {
                        fy.IsActive = false;
                        _context.Update(fy);
                    }
                }

                try
                {
                    _context.Update(model);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Financial Year updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.FinancialYearMasters.Any(e => e.FinId == model.FinId))
                        return NotFound();
                    else
                        throw;
                }
            }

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

            ViewBag.Countries = _context.Countries.ToList();
            return View(model);
        }


        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var financial = await _context.FinancialYearMasters.FindAsync(id);
            if (financial != null)
            {
                _context.FinancialYearMasters.Remove(financial);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "FinancialYear deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
