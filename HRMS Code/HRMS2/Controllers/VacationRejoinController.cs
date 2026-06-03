using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class VacationRejoinController : Controller
    {
      
        private readonly HRMSDbContext _db;
        private readonly PermissionHelper _permissionHelper;
        public VacationRejoinController(HRMSDbContext db, PermissionHelper permissionHelper)
        {
            _db = db;
            _permissionHelper = permissionHelper;
        }
       
        public async Task<IActionResult> List()
        {
            var pageId = await _db.Pages
   .Where(p => p.PageName == "Vacation Rejoin")
   .Select(p => p.PageID)
   .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found.");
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

            if (!canView)
            {
                return RedirectToAction("AccessDenied", "Login");
            }
            var data = await _db.VacationRejoin
                .OrderByDescending(x => x.UpdatedDate)
                .ToListAsync();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;
            return View(data);
        }

        public IActionResult Index()
        {
            string loggedUser = User.Identity?.Name ?? "";
            var user = _db.Users.FirstOrDefault(u => u.Username == loggedUser);
            if (user == null) return View();

            var emp = _db.Employees.FirstOrDefault(e => e.EmployeeCode == user.Username || e.PersonalEmail == user.Email);
            int? loggedLocationId = emp?.EmploymentDetails.LocationId;
            string loggedEmpCode = emp?.EmployeeCode ?? "";

            var role = _db.Roles.FirstOrDefault(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            List<Employee> employeesList = new();

            if (roleName == "Admin")
            {
                employeesList = _db.Employees.ToList();
            }
            else if (roleName == "HR")
            {
                var loc = _db.LocationMasters.FirstOrDefault(l => l.LocationId == loggedLocationId);

                if (loc != null && loc.IsGlobal)
                {
                    var globalLocIds = _db.LocationMasters
                        .Where(l => l.IsGlobal)
                        .Select(l => l.LocationId)
                        .ToList();

                    employeesList = _db.Employees
                        .Where(e => globalLocIds.Contains(e.EmploymentDetails.LocationId))
                        .ToList();
                }
                else
                {
                    employeesList = _db.Employees
                        .Where(e => e.EmploymentDetails.LocationId == loggedLocationId)
                        .ToList();
                }
            }
            else
            {
                employeesList = _db.Employees
                    .Where(e => e.EmployeeCode == loggedEmpCode)
                    .ToList();
            }

            ViewBag.Employees = employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.EmployeeCode} - {e.FirstName} {e.LastName}"
                })
                .ToList();

            return View();
        }

        [HttpGet]
        public JsonResult GetEmployee(string empCode)
        {
            var emp = _db.Employees.FirstOrDefault(x => x.EmployeeCode == empCode);
            if (emp == null) return Json(null);

            string dojFormatted = emp.EmploymentDetails.DateOfJoining.HasValue
                ? emp.EmploymentDetails.DateOfJoining.Value.ToString("yyyy-MM-dd")
                : "";

            return Json(new
            {
                name = emp.FirstName + " " + emp.LastName,
                company = emp.EmploymentDetails.CompanyId,
                location = emp.EmploymentDetails.LocationId,
                category = emp.EmploymentDetails.EmployeeCategoryId,
                doj = dojFormatted
            });
        }

        [HttpPost]
        public async Task<IActionResult> Save(VacationRejoin model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter valid rejoining date";
                return RedirectToAction("Index");
            }

            var record = await _db.VacationRejoin.FirstOrDefaultAsync(x => x.EmpCode == model.EmpCode);

            if (record == null)
            {
                record = new VacationRejoin
                {
                    EmpCode = model.EmpCode,
                    EmpName = model.EmpName,
                    CompanyId = model.CompanyId,
                    LocationId = model.LocationId,
                    CategoryId = model.CategoryId,
                    RejoinDate = model.RejoinDate,
                    UpdatedDate = DateTime.Now
                };
                _db.VacationRejoin.Add(record);
            }
            else
            {
                _db.VacationRejoinHistory.Add(new VacationRejoinHistory
                {
                    EmpCode = record.EmpCode,
                    EmpName = record.EmpName,
                    OldRejoinDate = record.RejoinDate,
                    NewRejoinDate = model.RejoinDate,
                    UpdatedDate = DateTime.Now
                });

                record.RejoinDate = model.RejoinDate;
                record.UpdatedDate = DateTime.Now;
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "Rejoining date saved successfully!";
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> Delete(int id)
        {
            var rec = await _db.VacationRejoin.FirstOrDefaultAsync(x => x.Id == id);

            if (rec != null)
            {
                _db.VacationRejoin.Remove(rec);
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = "Record deleted successfully!";
            return RedirectToAction("List");
        }
    
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var rec = await _db.VacationRejoin.FirstOrDefaultAsync(x => x.Id == id);

            if (rec == null)
                return RedirectToAction("List");

            // Load employees for dropdown
            ViewBag.Employees = _db.Employees
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.EmployeeCode} - {e.FirstName} {e.LastName}"
                }).ToList();

            return View(rec);
        }
        [HttpPost]
        public async Task<IActionResult> Edit(VacationRejoin model)
        {
            var rec = await _db.VacationRejoin.FirstOrDefaultAsync(x => x.Id == model.Id);

            if (rec == null)
                return RedirectToAction("List");

            // Save history
            _db.VacationRejoinHistory.Add(new VacationRejoinHistory
            {
                EmpCode = rec.EmpCode,
                EmpName = rec.EmpName,
                OldRejoinDate = rec.RejoinDate,
                NewRejoinDate = model.RejoinDate,
                UpdatedDate = DateTime.Now
            });

            rec.EmpCode = model.EmpCode;
            rec.EmpName = model.EmpName;
            rec.CompanyId = model.CompanyId;
            rec.LocationId = model.LocationId;
            rec.CategoryId = model.CategoryId;
            rec.RejoinDate = model.RejoinDate;
            rec.UpdatedDate = DateTime.Now;

            await _db.SaveChangesAsync();

            TempData["Success"] = "Rejoining updated successfully!";
            return RedirectToAction("List");
        }
    }
}
