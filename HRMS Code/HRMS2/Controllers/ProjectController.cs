using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    public class ProjectController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;

        public ProjectController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Project")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
            }

            // Permission checks
            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);
            var canMasking = await _permissionHelper.HasPermissionAsync(pageId, 7);

            // Access restrictions
            if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = canMasking = true;
            }

            // Load Project list (with Company & Location)
            var projects = canView
                ? await _context.ProjectMasters
                    .Include(p => p.Company)
                    .Include(p => p.Location)
                    .OrderByDescending(p => p.ProjectId)
                    .ToListAsync()
                : new List<ProjectMaster>();

            ViewBag.EmpNames = _context.Employees.Include(e => e.EmploymentDetails)
       .ToDictionary(e => e.Id,
                     e => (e.GetFullName()).Trim());

            // Pass permissions to View
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(projects);
        }

        [HttpGet]
        public JsonResult GetLocationsByCompany(int companyId)
        {
            var locations = _context.LocationMasters
                                    .Where(l => l.Ref_CompanyId == companyId)
                                    .Select(l => new { l.LocationId, l.LocationName })
                                    .ToList();

            return Json(locations);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var lastCode = _context.ProjectMasters
                .OrderByDescending(x => x.ProjectId)
                .Select(x => x.ProjectCode)
                .FirstOrDefault();

            string newCode = "PROJ0001"; 

            if (!string.IsNullOrEmpty(lastCode) && lastCode.Length >= 4)
            {
                int num = int.Parse(lastCode.Substring(4));
                newCode = "PROJ" + (num + 1).ToString("D4");
            }

            ViewBag.NewProjectCode = newCode;

            ViewBag.Corporates = _context.CorporateMasters
                .Where(c => c.IsActive)
                .FirstOrDefault();

            // ---- Company Dropdown (based on Corporate) ----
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

            ViewBag.Employees = _context.Employees
                .Select(c => new SelectListItem
                {
                    //Value = c.id.ToString(),
                    Value = c.EmployeeCode,
                    Text = c.EmployeeCode + " - " + c.GetFullName()
                })
                .ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjectMaster project)
        {
            if (ModelState.IsValid)
            {
                if (project != null)
                {
                    int userId = HttpContext.GetUserId(); 

                    project.CreatedBy = userId.ToString();
                    project.CreatedDate = DateTime.Now;
                    project.IsActive = true;

                    _context.Add(project);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Project saved successfully!";
                    return RedirectToAction(nameof(Index));
                }
            }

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

            return View(project);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var project = await _context.ProjectMasters.FindAsync(id);
            if (project == null)
                return NotFound();

            // ---- Corporate ----
            var corporate = await _context.CorporateMasters
                .Where(c => c.IsActive)
                .FirstOrDefaultAsync();
            ViewBag.Corporates = corporate;

            // ---- Companies ----
            if (corporate != null)
            {
                int corporateId = corporate.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateId && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName,
                        Selected = c.CompanyId == project.Ref_CompanyId
                    })
                    .ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            // ---- Employees ----
            ViewBag.Employees = _context.Employees
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = e.EmployeeCode + " - " + e.GetFullName(),
                    Selected = e.EmployeeCode == project.ProjectManager
                })
                .ToList();

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == project.Ref_CompanyId)
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = l.LocationId == project.Ref_LocationId
                })
                .ToList();

            return View(project);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProjectMaster project)
        {
            if (id != project.ProjectId)
                return NotFound();

            if (!ModelState.IsValid)
            {
                var corporate = await _context.CorporateMasters
                    .Where(c => c.IsActive)
                    .FirstOrDefaultAsync();
                ViewBag.Corporates = corporate;

                if (corporate != null)
                {
                    int corporateId = corporate.CorporateId;

                    ViewBag.Companies = _context.CompanyMasters
                        .Where(c => c.Ref_CorporateId == corporateId && c.IsActive)
                        .Select(c => new SelectListItem
                        {
                            Value = c.CompanyId.ToString(),
                            Text = c.CompanyName,
                            Selected = c.CompanyId == project.Ref_CompanyId
                        })
                        .ToList();
                }

                ViewBag.Employees = _context.Employees
                    .Select(e => new SelectListItem
                    {
                        Value = e.EmployeeCode,
                        Text = e.EmployeeCode + " - " + e.GetFullName(),
                        Selected = e.EmployeeCode == project.ProjectManager
                    })
                    .ToList();

                ViewBag.Locations = _context.LocationMasters
                    .Where(l => l.Ref_CompanyId == project.Ref_CompanyId)
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName,
                        Selected = l.LocationId == project.Ref_LocationId
                    })
                    .ToList();

                return View(project);
            }

            try
            {
                var existingProject = await _context.ProjectMasters.FindAsync(id);
                if (existingProject == null)
                    return NotFound();

                existingProject.Ref_CompanyId = project.Ref_CompanyId;
                existingProject.Ref_LocationId = project.Ref_LocationId;
                existingProject.ProjectManager = project.ProjectManager;
                existingProject.StartDate = project.StartDate;
                existingProject.EndDate = project.EndDate;
                existingProject.ProjectDescription = project.ProjectDescription;
                existingProject.IsActive = project.IsActive;

                _context.Update(existingProject);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Project updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.ProjectMasters.Any(e => e.ProjectId == project.ProjectId))
                    return NotFound();
                else
                    throw;
            }
        }



    }
}
