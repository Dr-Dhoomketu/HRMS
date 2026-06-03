using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace HRMS2.Controllers
{
    public class DepartmentController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        private readonly IDropdownService _dropdownService;
        public DepartmentController(PermissionHelper permissionHelper, HRMSDbContext context, IDropdownService dropdownService)
        {
            _dropdownService = dropdownService;
            _permissionHelper = permissionHelper;
            _context = context;
        }
        //public async Task<IActionResult> Index()
        //{
        //    var departments = await _context.DepartmentMasters
        //    .Include(d => d.Company)
        //    .Include(d => d.Location)
        //    .ToListAsync();

        //    return View(departments);
        //}

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Department") 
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

            var departments = canView
                ? await _context.DepartmentMasters
                    .Include(d => d.Company)
                    .Include(d => d.Location)
                    .ToListAsync()
                : new List<DepartmentMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(departments);
        }


        [HttpGet]
        public async Task<IActionResult> CreateDepartment()
        {
            var lastCode = _context.DepartmentMasters
                .OrderByDescending(x => x.DepartmentId)
                .Select(x => x.DepartmentCode)
                .FirstOrDefault();

            string newCode = "DEP0001"; // default first code

            if (!string.IsNullOrEmpty(lastCode))
            {
                int num = int.Parse(lastCode.Substring(3));
                newCode = "DEP" + (num + 1).ToString("D4");
            }

            ViewBag.NewDepartmentCode = newCode;

            //ViewBag.Companies = _context.CompanyMasters.ToList();

            //ViewBag.Corporates = _context.CorporateMasters
            //                    .Where(c => c.IsActive)
            //                    .FirstOrDefault();

            //if (ViewBag.Corporates != null)
            //{
            //    int corporateid = (int)ViewBag.Corporates.CorporateId;

            //    ViewBag.Companies = _context.CompanyMasters
            //        .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
            //        .Select(c => new SelectListItem
            //        {
            //            Value = c.CompanyId.ToString(),
            //            Text = c.CompanyName
            //        })
            //        .ToList();
            //}
            //else
            //{
            //    ViewBag.Companies = new List<SelectListItem>();
            //}
            ViewBag.Companies = await _dropdownService.GetCompanySelectList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDepartment(DepartmentMaster department)
        {
            if (ModelState.IsValid)
            {
                if (department != null)
                {
                    department.CreatedDate = DateTime.Now;
                    department.IsActive = true;

                    _context.Add(department);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Department saved successfully!";

                    return RedirectToAction(nameof(Index));
                }
            }

            var lastCode = _context.DepartmentMasters
               .OrderByDescending(x => x.DepartmentId)
               .Select(x => x.DepartmentCode)
               .FirstOrDefault();

            string newCode = "DEP0001"; // default first code

            if (!string.IsNullOrEmpty(lastCode))
            {
                int num = int.Parse(lastCode.Substring(3));
                newCode = "DEP" + (num + 1).ToString("D4");
            }

            ViewBag.NewDepartmentCode = newCode;

            //ViewBag.Corporates = _context.CorporateMasters
            //                    .Where(c => c.IsActive)
            //                    .FirstOrDefault();

            //if (ViewBag.Corporates != null)
            //{
            //    int corporateid = (int)ViewBag.Corporates.CorporateId;

            //    ViewBag.Companies = _context.CompanyMasters
            //        .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
            //        .Select(c => new SelectListItem
            //        {
            //            Value = c.CompanyId.ToString(),
            //            Text = c.CompanyName
            //        })
            //        .ToList();
            //}
            //else
            //{
            //    ViewBag.Companies = new List<SelectListItem>();
            //}
            ViewBag.Companies = await _dropdownService.GetCompanySelectList();

            return View(department);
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
        public IActionResult Edit(int id)
        {
            var department = _context.DepartmentMasters.FirstOrDefault(d => d.DepartmentId == id);
            if (department == null)
            {
                return NotFound();
            }

            //ViewBag.Corporates = _context.CorporateMasters
            //                    .Where(c => c.IsActive)
            //                    .FirstOrDefault();

            //if (ViewBag.Corporates != null)
            //{
            //    int corporateid = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c =>  c.IsActive)
                    .Select(c => new
                    {
                        c.CompanyId,
                        c.CompanyName,
                        c.CompanyCode
                    }).ToList();
            //}
            //else
            //{
            //    ViewBag.Companies = new List<SelectListItem>();
            //}

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == department.Ref_CompanyId && l.IsActive == true)
                .ToList();

            return View(department);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditDepartment(DepartmentMaster model)
        {
            if (ModelState.IsValid)
            {
                var existing = _context.DepartmentMasters.FirstOrDefault(d => d.DepartmentId == model.DepartmentId);
                if (existing == null)
                {
                    return NotFound();
                }

                existing.Ref_CompanyId = model.Ref_CompanyId;
                existing.Ref_LocationId = model.Ref_LocationId;
                existing.DepartmentCode = model.DepartmentCode;
                existing.DepartmentName = model.DepartmentName;
                existing.Description = model.Description;
                existing.FromDate = model.FromDate;
                existing.ToDate = model.ToDate;
                existing.IsActive = model.IsActive;

                _context.DepartmentMasters.Update(existing);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Department updated successfully!";

                return RedirectToAction("Index");
            }

            var lastCode = _context.DepartmentMasters
               .OrderByDescending(x => x.DepartmentId)
               .Select(x => x.DepartmentCode)
               .FirstOrDefault();

            string newCode = "DEP0001"; // default first code

            if (!string.IsNullOrEmpty(lastCode))
            {
                int num = int.Parse(lastCode.Substring(3));
                newCode = "DEP" + (num + 1).ToString("D4");
            }

            ViewBag.NewDepartmentCode = newCode;

            ViewBag.Companies = _context.CompanyMasters.ToList();
            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == model.Ref_CompanyId && l.IsActive == true)
                .ToList();

            return View(model);
        }

        
    }
}

