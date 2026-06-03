using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class CurrencyController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        public CurrencyController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }
        //[HttpGet]
        //public async Task<IActionResult> Index()
        //{
        //    var currencies = await _context.CurrencyMasters.ToListAsync();
        //    return View(currencies);
        //}

        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Currency")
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

            var currencies = canView
                             ? await _context.CurrencyMasters
                             .Include(x=> x.LocationMaster)
                             .Include(x=> x.Country).ToListAsync()
                             : new List<CurrencyMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(currencies);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var lastcode = _context.CurrencyMasters.OrderByDescending(x => x.CurrencyId)
                .Select(x => x.CurrencyCode).FirstOrDefault();

            string newCode = "CUR0001"; 
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "CUR" + (num + 1).ToString("D4");
            }

            ViewBag.NewCurrencyCode = newCode;

            ViewBag.Locations = _context.LocationMasters.ToList();
            ViewBag.Countries = _context.Countries
                                .Select(c => new { c.Id, c.Name })
                                .ToList();
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Create(CurrencyMaster currency)
        {
            currency.CreatedDate = DateTime.Now;
            currency.CurrencyCode = currency.CurrencyCode == null ? "" : currency.CurrencyCode;
            if (ModelState.IsValid)
            {
                _context.Add(currency);
                await _context.SaveChangesAsync();

                //string Prefix = "Curr";
                //currency.CurrencyCode = $"{Prefix}-{currency.CurrencyId}";
                //_context.CurrencyMasters.Update(currency);
                //_context.SaveChanges();

                TempData["SuccessMessage"] = "Currency saved successfully!";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Locations = _context.LocationMasters.ToList();
            return View(currency);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var currency = _context.CurrencyMasters.FirstOrDefault(c => c.CurrencyId == id);
            if (currency == null)
            {
                return NotFound();
            }

            ViewBag.Locations = _context.LocationMasters.ToList();
            ViewBag.Countries = _context.Countries.Distinct().ToList();
            return View(currency);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(CurrencyMaster model)
        {
            if (ModelState.IsValid)
            {
                var currency = _context.CurrencyMasters.FirstOrDefault(c => c.CurrencyId == model.CurrencyId);
                if (currency == null)
                {
                    return NotFound();
                }

                currency.CurrencyCode = model.CurrencyCode;
                currency.CurrencyName = model.CurrencyName;
                currency.Symbol = model.Symbol;
                currency.CountryId = model.CountryId;
                currency.Ref_LocationId = model.Ref_LocationId;
                currency.FromDate = model.FromDate;
                currency.ToDate = model.ToDate;
                currency.IsActive = model.IsActive;
                currency.ModifiedDate = DateTime.Now;

                _context.Update(currency);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Currency updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Locations = _context.LocationMasters.ToList();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var currency = await _context.CurrencyMasters.FindAsync(id);
            if (currency != null)
            {
                _context.CurrencyMasters.Remove(currency);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Currency deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }

}
