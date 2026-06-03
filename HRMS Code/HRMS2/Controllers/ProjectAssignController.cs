using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class ProjectAssignController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;

        public ProjectAssignController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "ProjectAssign")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
            }

            // ----- Permission checks -----
            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);
            var canMasking = await _permissionHelper.HasPermissionAsync(pageId, 7);

            // ----- Access restrictions -----
            if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = canMasking = true;
            }

            // ----- Load Project Assignments -----
            var projectAssigns = canView
                ? await _context.ProjectAssign
                    .Include(p => p.Employee)
                    .Include(p => p.Project)
                    .Include(p => p.Company)
                    .Include(p => p.Location)
                    .OrderByDescending(p => p.Id)
                    .ToListAsync()
                : new List<ProjectAssign>();

            // ----- Pass permissions to View -----
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(projectAssigns);
        }

        [HttpGet]
        public IActionResult Create()
        {
            // --- Default Corporate ---
            var corporate = _context.CorporateMasters
                .Where(c => c.IsActive)
                .FirstOrDefault();

            ViewBag.Corporates = corporate;

            // --- Company Dropdown (based on Corporate) ---
            if (corporate != null)
            {
                int corporateId = corporate.CorporateId;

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

            // --- Empty Location Dropdown initially ---
            ViewBag.Locations = new List<SelectListItem>();

            // --- Employee Dropdown ---
            ViewBag.Employees = _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = e.EmployeeCode + " - " + e.GetFullName()
                })
                .ToList();

            // --- Project Dropdown ---
            ViewBag.Projects = _context.ProjectMasters
                .Where(p => p.IsActive)
                .Select(p => new SelectListItem
                {
                    Value = p.ProjectId.ToString(),
                    Text = p.ProjectDescription
                })
                .ToList();

            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjectAssign projectAssign)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    projectAssign.CreatedDate = DateTime.Now;
                    projectAssign.IsActive = projectAssign.IsActive;

                    _context.ProjectAssign.Add(projectAssign);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Project assigned successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "An error occurred while saving: " + ex.Message);
                }
            }


            var corporate = _context.CorporateMasters
                .Where(c => c.IsActive)
                .FirstOrDefault();

            ViewBag.Corporates = corporate;

            if (corporate != null)
            {
                int corporateId = corporate.CorporateId;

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
                .Where(l => l.Ref_CompanyId == projectAssign.Ref_CompanyId && l.IsActive == true)
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName
                })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = e.EmployeeCode + " - " + e.GetFullName()
                })
                .ToList();

            ViewBag.Projects = _context.ProjectMasters
                .Where(p => p.IsActive)
                .Select(p => new SelectListItem
                {
                    Value = p.ProjectId.ToString(),
                    Text = p.ProjectDescription
                })
                .ToList();

            return View(projectAssign);
        }

        //[HttpGet]
        //public JsonResult GetLocationsByCompany(int companyId)
        //{
        //    var locations = _context.LocationMasters
        //                             .Where(l => l.Ref_CompanyId == companyId)
        //                             .Select(l => new { l.LocationId, l.LocationName })
        //                             .ToList();

        //    return Json(locations);
        //}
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
        public async Task<IActionResult> Edit(int id)
        {
            var projectAssign = await _context.ProjectAssign.FindAsync(id);
            if (projectAssign == null)
            {
                return NotFound();
            }

            var corporate = _context.CorporateMasters
                .Where(c => c.IsActive)
                .FirstOrDefault();

            if (corporate != null)
            {
                int corporateId = corporate.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateId && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName,
                        Selected = (c.CompanyId == projectAssign.Ref_CompanyId)
                    })
                    .ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == projectAssign.Ref_CompanyId && l.IsActive == true)
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = (l.LocationId == projectAssign.Ref_LocationId )
                })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = e.EmployeeCode + " - " + e.GetFullName(),
                    Selected = (e.EmployeeCode == projectAssign.EmployeeCode)
                })
                .ToList();

            ViewBag.Projects = _context.ProjectMasters
                .Where(p => p.IsActive)
                .Select(p => new SelectListItem
                {
                    Value = p.ProjectId.ToString(),
                    Text = p.ProjectDescription,
                    Selected = (p.ProjectId == projectAssign.ProjectId)
                })
                .ToList();

            return View(projectAssign);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProjectAssign projectAssign)
        {
            if (id != projectAssign.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.ProjectAssign.FindAsync(id);
                    if (existing == null)
                        return NotFound();

                    existing.Ref_CompanyId = projectAssign.Ref_CompanyId;
                    existing.Ref_LocationId = projectAssign.Ref_LocationId;
                    existing.EmployeeCode = projectAssign.EmployeeCode;
                    existing.ProjectId = projectAssign.ProjectId;
                    existing.FromDate = projectAssign.FromDate;
                    existing.ToDate = projectAssign.ToDate;
                    existing.IsActive = projectAssign.IsActive;
                    existing.ModifiedDate = DateTime.Now;

                    _context.Update(existing);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Project updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error while updating: " + ex.Message);
                }
            }

            // Repopulate dropdowns when ModelState fails
            var corporate = _context.CorporateMasters.FirstOrDefault(c => c.IsActive);
            if (corporate != null)
            {
                int corporateId = corporate.CorporateId;
                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateId && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName,
                        Selected = (c.CompanyId == projectAssign.Ref_CompanyId)
                    }).ToList();
            }

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == projectAssign.Ref_CompanyId)
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = (l.LocationId == projectAssign.Ref_LocationId)
                }).ToList();

            ViewBag.Employees = _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = e.EmployeeCode + " - " + e.GetFullName(),
                    Selected = (e.EmployeeCode == projectAssign.EmployeeCode)
                }).ToList();

            ViewBag.Projects = _context.ProjectMasters
                .Where(p => p.IsActive)
                .Select(p => new SelectListItem
                {
                    Value = p.ProjectId.ToString(),
                    Text = p.ProjectDescription,
                    Selected = (p.ProjectId == projectAssign.ProjectId)
                }).ToList();

            return View(projectAssign);
        }


    }
}
