using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class CorporateMasterController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        private readonly IWebHostEnvironment _env;

        public CorporateMasterController(PermissionHelper permissionHelper, HRMSDbContext context, IWebHostEnvironment env)
        {
            _permissionHelper = permissionHelper;
            _context = context;
            _env = env;
        }

        //[HttpGet]
        //public async Task<IActionResult> Index()
        //{
        //    var pageId = await _context.Pages
        //        .Where(p => p.PageName == "Corporate")
        //        .Select(p => p.PageID)
        //        .FirstOrDefaultAsync();

        //    if (pageId == Guid.Empty)
        //    {
        //        return NotFound("Page not found in database.");
        //    }

        //    var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
        //    var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
        //    var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
        //    var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
        //    var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
        //    var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);
        //    var canMasking = await _permissionHelper.HasPermissionAsync(pageId, 7);

        //    if (canNoAccess)
        //    {
        //        return RedirectToAction("AccessDenied", "Login");
        //    }

        //    if (canFullAccess)
        //    {
        //        canView = canAdd = canEdit = canDelete = canMasking = true;
        //    }

        //    var corporates = canView
        //        ? await _context.CorporateMasters.ToListAsync()
        //        : new List<CorporateMaster>();

        //    ViewBag.CanAdd = canAdd;
        //    ViewBag.CanEdit = canEdit;
        //    ViewBag.CanDelete = canDelete;
        //    ViewBag.CanView = canView;
        //    ViewBag.CanMasking = canMasking;

        //    return View(corporates);
        //}

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Corporate")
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

            //var corporates = canView
            //    ? await _context.CorporateMasters.ToListAsync()
            //    : new List<CorporateMaster>();

            ////  find duplicate corporate codes
            //var duplicateCodes = corporates
            //    .GroupBy(c => c.CorporateCode)
            //    .Where(g => g.Count() > 1)
            //    .Select(g => g.Key)
            //    .ToList();

            ////  store edit restrictions in ViewBag
            //ViewBag.RestrictedEditIds = corporates
            //    .Where(c => duplicateCodes.Contains(c.CorporateCode) && c.IsActive == false)
            //    .Select(c => c.CorporateId)
            //    .ToList();

            var corporates = canView
        ? await _context.CorporateMasters
            .OrderBy(c => c.CorporateCode)
            .ThenBy(c => c.FromDate)
            .ToListAsync()
        : new List<CorporateMaster>();

            var duplicateGroups = corporates
                .GroupBy(c => c.CorporateCode)
                .ToList();

            var restrictedEditIds = new List<int>();

            foreach (var group in duplicateGroups)
            {
                bool hasActive = group.Any(c => c.IsActive);
                var orderedGroup = group.OrderByDescending(c => c.ToDate).ToList();

                if (hasActive)
                {
                    restrictedEditIds.AddRange(
                        group.Where(c => !c.IsActive)
                             .Select(c => c.CorporateId)
                             .ToList()
                    );
                }
                else
                {
                    var lastRecord = orderedGroup.FirstOrDefault(); 
                    var others = orderedGroup.Skip(1); 
                    restrictedEditIds.AddRange(others.Select(c => c.CorporateId));
                }
            }

            // if active Corporate exists for code CORP0001
            bool hasActiveCorporate = corporates.Any(c => c.CorporateCode == "CORP0001");
            ViewBag.HasActiveCorporate = hasActiveCorporate;

            ViewBag.RestrictedEditIds = restrictedEditIds;

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(corporates);
        }



        [HttpGet]
        public IActionResult Create()
        {
            var lastcode = _context.CorporateMasters.OrderByDescending(x => x.CorporateId)
                .Select(x => x.CorporateCode).FirstOrDefault();

            string newCode = "CORP0001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(4));
                newCode = "CORP" + (num + 1).ToString("D4");
            }

            ViewBag.NewCorporateCode = newCode;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CorporateMaster corporate, IFormFile CorporateLogo)
        {
            if (ModelState.IsValid)
            {
                if (CorporateLogo != null && CorporateLogo.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + CorporateLogo.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await CorporateLogo.CopyToAsync(stream);
                    }

                    corporate.CorporateLogo = "/uploads/" + uniqueFileName;
                }

                _context.Add(corporate);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Corporate saved successfully!";
                return RedirectToAction(nameof(Index));
            }

            var lastcode = _context.CorporateMasters.OrderByDescending(x => x.CorporateId)
                .Select(x => x.CorporateCode).FirstOrDefault();

            string newCode = "CORP0001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(4));
                newCode = "CORP" + (num + 1).ToString("D4");
            }

            ViewBag.NewCorporateCode = newCode;
            return View(corporate);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var corporate = _context.CorporateMasters.FirstOrDefault(c => c.CorporateId == id);
            if (corporate == null)
            {
                return NotFound();
            }

            return View(corporate);
        }
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Edit(int id, CorporateMaster corporate, IFormFile? CorporateLogo)
        //{
        //    if (id != corporate.CorporateId)
        //    {
        //        return NotFound();
        //    }

        //    if (ModelState.IsValid)
        //    {
        //        try
        //        {
        //            if (CorporateLogo != null && CorporateLogo.Length > 0)
        //            {
        //                var fileName = Path.GetFileName(CorporateLogo.FileName);
        //                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", fileName);

        //                using (var stream = new FileStream(filePath, FileMode.Create))
        //                {
        //                    await CorporateLogo.CopyToAsync(stream);
        //                }

        //                corporate.CorporateLogo = "/uploads/" + fileName;
        //            }



        //            _context.Update(corporate);
        //            TempData["SuccessMessage"] = "Corporate updated successfully!";
        //            await _context.SaveChangesAsync();
        //        }
        //        catch (DbUpdateConcurrencyException)
        //        {
        //            if (!_context.CorporateMasters.Any(e => e.CorporateId == corporate.CorporateId))
        //            {
        //                return NotFound();
        //            }
        //            else
        //            {
        //                throw;
        //            }
        //        }
        //        return RedirectToAction(nameof(Index));
        //    }
        //    return View(corporate);
        //}

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CorporateMaster corporate, IFormFile? CorporateLogo)
        {
            if (id != corporate.CorporateId)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existingCorporate = await _context.CorporateMasters
                        .FirstOrDefaultAsync(c => c.CorporateId == id);

                    if (existingCorporate == null)
                        return NotFound();

                    //if (CorporateLogo != null && CorporateLogo.Length > 0)
                    //{
                    //    var fileName = Path.GetFileName(CorporateLogo.FileName);
                    //    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", fileName);

                    //    using (var stream = new FileStream(filePath, FileMode.Create))
                    //    {
                    //        await CorporateLogo.CopyToAsync(stream);
                    //    }

                    //    corporate.CorporateLogo = "/uploads/" + fileName;
                    //}
                    //else
                    //{
                    //    corporate.CorporateLogo = existingCorporate.CorporateLogo;
                    //}

                    if (CorporateLogo != null && CorporateLogo.Length > 0)
                    {
                        string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }

                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + CorporateLogo.FileName;
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await CorporateLogo.CopyToAsync(stream);
                        }

                        corporate.CorporateLogo = "/uploads/" + uniqueFileName;
                    }
                    else
                    {
                        corporate.CorporateLogo = existingCorporate.CorporateLogo;
                    }

                    // --- If FromDate changed ---
                    if (existingCorporate.FromDate != corporate.FromDate)
                    {
                        // old record inactive
                        existingCorporate.IsActive = false;
                        //existingCorporate.ToDate = corporate.ToDate;
                        _context.Update(existingCorporate);

                        // Create new record
                        corporate.CorporateId = 0;  // new ID
                        corporate.ToDate = null;    
                        corporate.IsActive = true;
                        _context.Add(corporate);

                        TempData["SuccessMessage"] = "Corporate created as new entry due to FromDate change!";
                    }
                    else
                    {
                        // (no tracking conflict)
                        existingCorporate.CorporateCode = corporate.CorporateCode;
                        existingCorporate.CorporateName = corporate.CorporateName;
                        existingCorporate.CorporateLogo = corporate.CorporateLogo;
                        existingCorporate.FromDate = corporate.FromDate;
                        existingCorporate.ToDate = corporate.ToDate;

                        existingCorporate.IsActive = corporate.ToDate == null;

                        _context.Update(existingCorporate);
                        TempData["SuccessMessage"] = "Corporate updated successfully!";
                    }

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.CorporateMasters.Any(e => e.CorporateId == corporate.CorporateId))
                        return NotFound();
                    else
                        throw;
                }

                return RedirectToAction(nameof(Index));
            }

            return View(corporate);
        }



        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var corporate = await _context.CorporateMasters.FindAsync(id);
            if (corporate != null)
            {
                _context.CorporateMasters.Remove(corporate);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Corporate deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
