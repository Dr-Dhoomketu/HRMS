using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class CompanyController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        public CompanyController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Company")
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

            var companies = canView ? await _context.CompanyMasters
                .Include(c => c.Country)
                .Include(c => c.State)
                .Include(c => c.City)
                .OrderBy(c => c.CompanyCode)
                .ThenBy(c => c.FromDate)
                .ToListAsync()
                : new List<CompanyMaster>();

            // ===================== LICENSE CHECK =====================

            var license = await _context.ApplicationLicenses
                .Where(x => x.IsActive && x.No_Of_Company != null)
                .OrderByDescending(x => x.LicenseID)
                .Select(x => x.No_Of_Company)
                .FirstOrDefaultAsync();

            int activeCompanies = await _context.CompanyMasters
                .Where(c => c.IsActive)
                .CountAsync();

            ViewBag.IsCompanyLimitExceeded = activeCompanies >= license;

            // ===================== END LICENSE CHECK =====================

            // --- Group companies by CompanyCode ---
            var duplicateCompanyGroups = companies
                .GroupBy(c => c.CompanyCode)
                .ToList();

            var restrictedCompanyEditIds = new List<int>();

            foreach (var group in duplicateCompanyGroups)
            {
                bool hasActive = group.Any(c => c.IsActive);
                var orderedGroup = group.OrderByDescending(c => c.ToDate).ToList();

                if (hasActive)
                {
                    restrictedCompanyEditIds.AddRange(
                        group.Where(c => !c.IsActive)
                             .Select(c => c.CompanyId)
                             .ToList()
                    );
                }
                else
                {
                    // No active record → only the latest (by ToDate) is editable
                    var lastRecord = orderedGroup.FirstOrDefault();
                    var others = orderedGroup.Skip(1);
                    restrictedCompanyEditIds.AddRange(others.Select(c => c.CompanyId));
                }
            }

            ViewBag.RestrictedCompanyEditIds = restrictedCompanyEditIds;

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(companies);
        }


        [HttpGet]
        public async Task<IActionResult> CreateCompany()
        {
            LoadDropdownData();
            return View();
        }

        public void LoadDropdownData()
        {
            var lastcode = _context.CompanyMasters
                    .OrderByDescending(x => Convert.ToInt32(x.CompanyCode.Substring(3)))
                    .Select(x => x.CompanyCode)
                    .FirstOrDefault();

            string newCode = "COM0001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "COM" + (num + 1).ToString("D4");
            }
            ViewBag.NewCompanyCode = newCode;

            ViewBag.Corporates = _context.CorporateMasters
                               .Where(c => c.IsActive)
                               .FirstOrDefault();

            ViewBag.Countries = _context.Countries
                                .Select(c => new { c.Id, c.Name })
                                .ToList();
        }

        [HttpPost]
        public IActionResult CreateCompany(CompanyMaster companyMaster, IFormFile LogoPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(companyMaster.CompanyName))
                {
                    ModelState.AddModelError("CompanyName", "Company Name is required.");
                    LoadDropdownData();
                    BindStateCity(companyMaster);
                    return View(companyMaster);
                }

                // Duplicate check
                string companyName = companyMaster.CompanyName.Trim();

                bool isDuplicate = _context.CompanyMasters.Any(x =>
                    x.CompanyName == companyName &&
                    x.Ref_CorporateId == companyMaster.Ref_CorporateId &&
                    x.IsActive
                );

                if (isDuplicate)
                {
                    ModelState.AddModelError("CompanyName", "Company already exists.");
                    LoadDropdownData();
                    BindStateCity(companyMaster);
                    return View(companyMaster);
                }

                // Existing ModelState validation
                if (!ModelState.IsValid)
                {
                    LoadDropdownData();
                    BindStateCity(companyMaster);
                    return View(companyMaster);
                }

                if (LogoPath != null && LogoPath.Length > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var extension = Path.GetExtension(LogoPath.FileName).ToLower();

                    if (!allowedExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("LogoPath", "Only image files are allowed.");

                        return View(companyMaster);
                    }

                    var uniqueFileName = Guid.NewGuid().ToString() + extension;
                    var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    var filePath = Path.Combine(uploadPath, uniqueFileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        LogoPath.CopyTo(stream);
                    }

                    companyMaster.LogoPath = "/uploads/" + uniqueFileName;
                }

                companyMaster.CreatedDate = DateTime.Now;
                companyMaster.CreatedBy = 1;
                companyMaster.CompanyCode = companyMaster.CompanyCode == null ? "" : companyMaster.CompanyCode;

                _context.CompanyMasters.Add(companyMaster);
                _context.SaveChanges();


                TempData["SuccessMessage"] = "Company saved successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                throw;
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var company = _context.CompanyMasters
                            .Include(c => c.Country)
                            .Include(c => c.State)
                            .Include(c => c.City)
                            .FirstOrDefault(c => c.CompanyId == id);
            if (company == null)
            {
                return NotFound();
            }

            ViewBag.Corporates = await _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefaultAsync();

            ViewBag.Countries = new SelectList(_context.Countries, "Id", "Name", company.CountryId);
            ViewBag.States = new SelectList(_context.States, "Id", "Name", company.StateId);
            ViewBag.Cities = new SelectList(_context.Cities, "Id", "Name", company.CityId);

            return View(company);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CompanyMaster company, IFormFile? LogoPath)
        {
            if (id != company.CompanyId)
                return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Corporates = await _context.CorporateMasters
                    .Where(c => c.IsActive)
                    .FirstOrDefaultAsync();

                ViewBag.Countries = new SelectList(_context.Countries, "Id", "Name", company.CountryId);
                ViewBag.States = new SelectList(_context.States, "Id", "Name", company.StateId);
                ViewBag.Cities = new SelectList(_context.Cities, "Id", "Name", company.CityId);
                return View(company);
            }

            try
            {
                var existingCompany = await _context.CompanyMasters
                    .FirstOrDefaultAsync(c => c.CompanyId == id);

                if (existingCompany == null)
                    return NotFound();

                // --- Handle Logo Upload ---
                if (LogoPath != null && LogoPath.Length > 0)
                {
                    var fileName = Path.GetFileName(LogoPath.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await LogoPath.CopyToAsync(stream);
                    }

                    company.LogoPath = "/uploads/" + fileName;
                }
                else
                {
                    // Preserve existing logo if none uploaded
                    company.LogoPath = existingCompany.LogoPath;
                }

                // --- If FromDate changed → create new record ---
                if (existingCompany.FromDate != company.FromDate)
                {
                    // old record inactive
                    existingCompany.IsActive = false;
                    _context.Update(existingCompany);

                    // create new record
                    company.CompanyId = 0;
                    company.ToDate = null;
                    company.IsActive = true;
                    company.CreatedDate = DateTime.Now;

                    _context.Add(company);
                    TempData["SuccessMessage"] = "New company version created due to FromDate change!";
                }
                else
                {
                    // normal update
                    existingCompany.CompanyCode = company.CompanyCode;
                    existingCompany.CompanyName = company.CompanyName;
                    existingCompany.Ref_CorporateId = company.Ref_CorporateId;
                    existingCompany.FromDate = company.FromDate;
                    existingCompany.ToDate = company.ToDate;
                    existingCompany.LogoPath = company.LogoPath;
                    existingCompany.ModifiedDate = DateTime.Now;

                    existingCompany.IsActive = company.ToDate == null;
                    _context.Update(existingCompany);
                    TempData["SuccessMessage"] = "Company updated successfully!";
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.CompanyMasters.Any(e => e.CompanyId == company.CompanyId))
                    return NotFound();
                else
                    throw;
            }
        }

        private void BindStateCity(CompanyMaster model)
        {
            ViewBag.States = model.CountryId > 0
                ? new SelectList(
                    _context.States.Where(s => s.CountryId == model.CountryId),
                    "Id",
                    "Name",
                    model.StateId)
                : new SelectList(Enumerable.Empty<SelectListItem>());

            ViewBag.Cities = model.StateId > 0
                ? new SelectList(
                    _context.Cities.Where(c => c.StateId == model.StateId),
                    "Id",
                    "Name",
                    model.CityId)
                : new SelectList(Enumerable.Empty<SelectListItem>());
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

        //[HttpGet]
        //public async Task<IActionResult> Delete(int id)
        //{
        //    var company = await _context.CompanyMasters.FindAsync(id);
        //    if (company != null)
        //    {
        //        _context.CompanyMasters.Remove(company);
        //        await _context.SaveChangesAsync();
        //        TempData["SuccessMessage"] = "Company deleted successfully.";
        //    }

        //    return RedirectToAction(nameof(Index));
        //}
    }

}
