using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class DeputationController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        public DeputationController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Deputation")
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

            var deputations = canView
                ? await _context.Deputations.ToListAsync()
                : new List<Deputation>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(deputations);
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

            ViewBag.Employees = _context.Employees
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.EmployeeCode + " - " + c.GetFullName()
                })
                .ToList();

            ViewBag.Locations = _context.LocationMasters
                .Select(c => new SelectListItem
                {
                    Value = c.LocationCode,
                    Text = c.LocationCode
                })
                .ToList();

            ViewBag.Projects = _context.ProjectMasters
                .Select(c => new SelectListItem
                {
                    Value = c.ProjectCode,
                    Text = c.ProjectDescription
                })
                .ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Deputation deputation)
        {
            if (ModelState.IsValid)
            {
                int companyid = Convert.ToInt32(deputation.CompanyB);
                //int locationid = Convert.ToInt32(deputation.LocationB);
                int empid = Convert.ToInt32(deputation.EmployeeCode);
                int supervisorid = Convert.ToInt32(deputation.SupervisorB);


                deputation.CompanyB = _context.CompanyMasters.Where(c => c.CompanyId == companyid).Select(c => c.CompanyCode).FirstOrDefault();
                //deputation.LocationB = _context.LocationMasters.Where(l => l.LocationId == locationid).Select(c=> c.LocationCode).FirstOrDefault();
                deputation.EmployeeCode = _context.Employees.Where(e => e.Id == empid).Select(e => e.EmployeeCode).FirstOrDefault();
                deputation.SupervisorB = _context.Employees.Where(e => e.Id == supervisorid).Select(e => e.EmployeeCode).FirstOrDefault();
                _context.Add(deputation);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Deputation added successfully!";
                return RedirectToAction(nameof(Index));
            }

            return View(deputation);
        }

        [HttpGet]
        public JsonResult GetEmployeeDetailsById(int employeeId)
        {
            var employee = _context.Employees
                .Where(e => e.Id == employeeId)
                .Select(e => new
                {
                    e.EmployeeCode,
                    e.EmploymentDetails.CompanyId,
                    e.EmploymentDetails.LocationId,
                    e.EmploymentDetails.ReportingManagerId,
                    CompanyCode = _context.CompanyMasters
                        .Where(c => c.CompanyId == e.EmploymentDetails.CompanyId)
                        .Select(c => c.CompanyCode)
                        .FirstOrDefault(),
                    LocationCode = _context.LocationMasters
                        .Where(l => l.LocationId == e.EmploymentDetails.LocationId)
                        .Select(l => l.LocationCode)
                        .FirstOrDefault()
                })
                .FirstOrDefault();

            if (employee == null)
                return Json(new { success = false });

            var assignedProject = (from pa in _context.ProjectAssign
                                   join pm in _context.ProjectMasters on pa.ProjectId equals pm.ProjectId
                                   where pa.EmployeeCode == employee.EmployeeCode
                                   select new
                                   {
                                       pa.ProjectId,
                                       pm.ProjectCode,
                                       pm.ProjectDescription
                                   }).FirstOrDefault();

            return Json(new
            {
                success = true,
                companyId = employee.CompanyId,
                companyCode = employee.CompanyCode,
                locationId = employee.LocationId,
                locationCode = employee.LocationCode,
                supervisor = employee.ReportingManagerId,
                project = assignedProject
            });
        }

        public JsonResult GetLocationsByCompany(int companyId)
        {
            var locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == companyId)
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName
                })
                .ToList();

            return Json(locations);
        }
    }
}
