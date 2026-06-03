using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class ShiftController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccess;
        public ShiftController(PermissionHelper permissionHelper, HRMSDbContext context, UserAccessHelper userAccess)
        {
            _permissionHelper = permissionHelper;
            _context = context;
            _userAccess = userAccess;
        }
        //public IActionResult Index()
        //{
        //    var shifts =  _context.ShiftMasters
        //                      .Include(s => s.Company)
        //                      .Include(s => s.Location)
        //                      .ToList();
        //    return View(shifts);
        //}

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Shift") 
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

            //var shifts = canView
            //    ? await _context.ShiftMasters
            //        .Include(s => s.Company)
            //        .Include(s => s.Location)
            //        .ToListAsync()
            //    : new List<ShiftMaster>();

            var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();
            var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync();

            var shiftsQuery = _context.ShiftMasters
               .Include(s => s.Company)
               .Include(s => s.Location)
               .Where(s => accessibleCompanies.Contains(s.Ref_CompanyId));

            var shifts = canView
                ? await shiftsQuery.ToListAsync()
                : new List<ShiftMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(shifts);
        }


        [HttpGet]
        public IActionResult CreateShift()
        {
            var lastcode = _context.ShiftMasters.OrderByDescending(x => x.ShiftId)
                .Select(x => x.ShiftCode).FirstOrDefault();

            string newCode = "SHI000001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "SHI" + (num + 1).ToString("D6");
            }
            ViewBag.NewShiftCode = newCode;

            //ViewBag.Companies = _context.CompanyMasters.ToList();
            
            ViewBag.Corporates = _context.CorporateMasters.Where(c => c.IsActive).FirstOrDefault();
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

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateShift(ShiftMaster shift)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).ToList();
                foreach (var err in errors)
                {
                    Console.WriteLine(err.ErrorMessage); 
                }

                var lastcode = _context.ShiftMasters.OrderByDescending(x => x.ShiftId)
                .Select(x => x.ShiftCode).FirstOrDefault();

                string newCode = "SHI000001"; // default first code
                if (!string.IsNullOrEmpty(lastcode))
                {
                    int num = int.Parse(lastcode.Substring(3));
                    newCode = "SHI" + (num + 1).ToString("D6");
                }
                ViewBag.NewShiftCode = newCode;

                // --- If validation fails, reload dropdowns ---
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

                ViewBag.Locations = _context.LocationMasters
                    .Where(l => l.IsActive && l.Ref_CompanyId == shift.Ref_CompanyId)
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName,
                        Selected = (l.LocationId == shift.Ref_LocationId)
                    })
                    .ToList();

                return View(shift);
            }

            shift.CreatedDate = DateTime.Now;
            shift.IsActive = shift.IsActive;

            _context.ShiftMasters.Add(shift);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Shift saved successfully!";
            return RedirectToAction(nameof(Index));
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
        public IActionResult EditShift(int id)
        {
            var shifts = _context.ShiftMasters.FirstOrDefault(d => d.ShiftId == id);
            if (shifts == null)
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
                        })
                        .ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == shifts.Ref_CompanyId && l.IsActive == true)
                .ToList();

            return View(shifts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditShift(ShiftMaster model)
        {
            if (ModelState.IsValid)
            {
                var existing = _context.ShiftMasters.FirstOrDefault(d => d.ShiftId == model.ShiftId);
                if (existing == null)
                {
                    return NotFound();
                }

                existing.Ref_CompanyId = model.Ref_CompanyId;
                existing.Ref_LocationId = model.Ref_LocationId;
                existing.ShiftCode = model.ShiftCode;
                existing.ShiftName = model.ShiftName;
                existing.StartTime = model.StartTime;
                existing.EndTime = model.EndTime;
                existing.FromDate = model.FromDate;
                existing.ToDate = model.ToDate;
                existing.IsNightShift = model.IsNightShift;
                existing.Description = model.Description;
                existing.IsActive = model.IsActive;

                _context.ShiftMasters.Update(existing);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Shift updated successfully!";

                return RedirectToAction("Index");
            }

            var lastcode = _context.ShiftMasters.OrderByDescending(x => x.ShiftId)
                .Select(x => x.ShiftCode).FirstOrDefault();

            string newCode = "SHI000001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "SHI" + (num + 1).ToString("D6");
            }
            ViewBag.NewShiftCode = newCode;

            ViewBag.Companies = _context.CompanyMasters.ToList();
            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == model.Ref_CompanyId)
                .ToList();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var shift = await _context.ShiftMasters.FindAsync(id);
            if (shift != null)
            {
                _context.ShiftMasters.Remove(shift);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Shift deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }

    }
}
