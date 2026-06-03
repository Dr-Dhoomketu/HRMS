using System.Security.Claims;
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers.Recruitment
{
    [Authorize]
    public class JobController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly IDropdownService _dropdownService;
        private readonly PermissionHelper _permissionHelper;
        private readonly UserAccessHelper _userAccessHelper;

        public JobController(HRMSDbContext db, IDropdownService dropdownService, PermissionHelper permissionHelper, UserAccessHelper userAccessHelper)
        {
            _db = db;
            _dropdownService = dropdownService;
            _permissionHelper = permissionHelper;
            _userAccessHelper = userAccessHelper;
        }
        public async Task<IActionResult> Index()
        {
            var pageId = await _db.Pages
                .Where(p => p.PageName == "Job")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found.");
            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

            if (canNoAccess)
                return RedirectToAction("AccessDenied", "Login");

            if (canFullAccess)
                canAdd = canEdit = canDelete = canView = true;

            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            var list = new List<JobListVM>();
            if (canView)
            {
                list = await _db.Jobs.Where(a => allowedCompanies.Contains((int)a.CompanyId!))
                        .Where(a => allowedLocations.Contains((int)a.LocationId!))
                        .Select(x => new JobListVM
                        {
                            JobCode= x.JobCode,
                            Company = x.Company.CompanyName,
                            Location = x.Location.LocationName,
                            Department = x.Department.DepartmentName,
                            Designation = x.Designation.DesignationName,
                            NoOfVacancy = x.NoOfVacancy,
                            RequiredDate = x.RequiredDate
                        }).ToListAsync();
            }
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            return View(list);
        }
        public async Task<IActionResult> Create()
        {
            int empId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            Employee? emp = await _db.Employees.Include(x => x.EmploymentDetails).ThenInclude(x => x.Designation).FirstOrDefaultAsync(x => x.Id == empId);
            if (emp == null)
            {
                return NotFound();
            }
            Job job = new Job
            {
                JobCode = "TempCode",
                CompanyId = emp.EmploymentDetails?.CompanyId ?? 0,
                LocationId = emp.EmploymentDetails?.LocationId ?? 0,
                DepartmentId = emp.EmploymentDetails?.DepartmentId ?? 0
            };
            int designationLevel = emp.EmploymentDetails?.Designation?.Level ?? 0;
            await LoadDropdowns(emp.EmploymentDetails?.CompanyId ?? 0, emp.EmploymentDetails?.LocationId ?? 0, designationLevel);
            return View(job);
        }
        [HttpPost]
        public async Task<IActionResult> Create(Job job, int designationLevel)
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdowns(job.CompanyId ?? 0, job.LocationId ?? 0, designationLevel);
                return View(job);
            }
            job.RequesterId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            _db.Jobs.Add(job);
            await _db.SaveChangesAsync();
            foreach (var item in job.SelectedSKills)
            {
                await _db.SkillJobBinds.AddAsync(new SkillJobBind { SkillId = item, JobId = job.Id });
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Job {job.JobCode} created successfully, waiting for HR's Approval.";
            return RedirectToAction(nameof(Index));
        }
        #region Helper Function
        private async Task LoadDropdowns(int companyId, int locationId, int designationLevel)
        {
            ViewData["DesignationLevel"] = designationLevel;
            ViewBag.Companies = await _dropdownService.GetCompanySelectList();
            ViewBag.Locations = await _dropdownService.GetLocationSelectList(companyId);
            ViewBag.Departments = await _dropdownService.GetDepartmentSelectList(locationId);
            ViewBag.Designations = await _dropdownService.GetDesignationSelectList(locationId, designationLevel, true);
            ViewBag.Experience = await _dropdownService.GetLookupSelectList("LKP0031");
            ViewBag.Skills = await _dropdownService.GetSkillIdSelectList();
        }
        #endregion
    }
}
