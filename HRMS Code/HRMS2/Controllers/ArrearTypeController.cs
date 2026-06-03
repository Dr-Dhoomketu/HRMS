using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class ArrearTypeController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        public ArrearTypeController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "ArrearType")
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

            var arrearTypes = canView ? await _context.ArrearMastes.ToListAsync() : new List<ArrearTypeMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(arrearTypes);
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
        public async Task<IActionResult> Create()
        {
            var lastcode = _context.ArrearMastes.OrderByDescending(x => x.ArrearId)
                .Select(x => x.ArrearCode).FirstOrDefault();

            string newCode = "ARR0001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "ARR" + (num + 1).ToString("D4");
            }

            ViewBag.NewArrearCode = newCode;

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
        public async Task<IActionResult> Create(ArrearTypeMaster arrear)
        {
            if (ModelState.IsValid)
            {
                arrear.CreatedDate = DateTime.Now;
                _context.Add(arrear);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Arrear Type saved successfully!";
                return RedirectToAction("Index");
            }

            var lastcode = _context.ArrearMastes.OrderByDescending(x => x.ArrearId)
                .Select(x => x.ArrearCode).FirstOrDefault();

            string newCode = "ARR0001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "ARR" + (num + 1).ToString("D4");
            }

            ViewBag.NewArrearCode = newCode;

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

            if (arrear.Ref_CompanyId > 0)
            {
                ViewBag.Locations = _context.LocationMasters
                    .Where(l => l.Ref_CompanyId == arrear.Ref_CompanyId && l.IsActive)
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName
                    })
                    .ToList();
            }
            else
            {
                ViewBag.Locations = new List<SelectListItem>();
            }
            return View(arrear);
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var arrearType = await _context.ArrearMastes.FindAsync(id);
            if (arrearType == null)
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
                .Where(l => l.Ref_CompanyId == arrearType.Ref_CompanyId && l.IsActive == true)
                .ToList();

            return View(arrearType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ArrearTypeMaster arrearType)
        {
            if (id != arrearType.ArrearId) 
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(arrearType);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Arrear Type updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.ArrearMastes.Any(e => e.ArrearId == arrearType.ArrearId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            return View(arrearType);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var arrear = await _context.ArrearMastes.FindAsync(id);
            if (arrear != null)
            {
                _context.ArrearMastes.Remove(arrear);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Arrear deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
