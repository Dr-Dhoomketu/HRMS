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
    public class PenaltyController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccessHelper;
        public PenaltyController(PermissionHelper permissionHelper, HRMSDbContext context, UserAccessHelper userAccessHelper)
        {
            _context = context;
            _userAccessHelper = userAccessHelper;
            _permissionHelper = permissionHelper;
        }
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Penalty")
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

            var penaltiesQuery = _context.Penalties
                .Include(p => p.Employee)
                .OrderByDescending(p => p.PenaltyDate)
                .AsQueryable();

            var penalties = canView
                ? await penaltiesQuery.ToListAsync()
                : new List<Penalty>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(penalties);

            //var penalties = _context.Penalties
            //    //.Include(x => x.Employee)
            //    .OrderByDescending(x => x.PenaltyDate)
            //    .ToList();
            //return View(penalties);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            var employees = await _context.Employees
                .Where(e => allowedCompanies.Contains(e.EmploymentDetails.CompanyId)
                         && allowedLocations.Contains(e.EmploymentDetails.LocationId))
                .ToListAsync();

            ViewBag.Employees = employees
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = $"{e.EmployeeCode} - {e.GetFullName().Trim()}"
                })
                .OrderBy(e => e.Text)
                .ToList();

            //ViewBag.Employees = new List<SelectListItem>
            //    {
            //        new SelectListItem
            //        {
            //            Value = "1",
            //            Text = "Mohit"
            //        }
            //    };

            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Penalty model)
        {
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            string userId = userIdClaim?.Value ?? "0";
            //string userId = (HttpContext.Session.GetInt32("UserID") ?? 0).ToString();

            if (model.PenaltyType == "Amount")
            {
                if (model.PenaltyAmount == null || model.PenaltyAmount <= 0)
                    ModelState.AddModelError("PenaltyAmount", "Penalty amount is required");

                model.AttendanceType = null;
            }
            else if (model.PenaltyType == "Attendance")
            {
                if (string.IsNullOrEmpty(model.AttendanceType))
                    ModelState.AddModelError("AttendanceType", "Attendance type is required");

                model.PenaltyAmount = null;
            }

            //if (!ModelState.IsValid)
            //    return View(model);

            if (model.Id == 0)
            {
                model.CreatedOn = DateTime.Now;
                model.CreatedBy = userId;
                //model.IsActive = true;

                _context.Penalties.Add(model);
                TempData["success"] = "Penalty saved successfully";
            }

            else
            {
                var penalty = _context.Penalties.FirstOrDefault(x => x.Id == model.Id);
                if (penalty == null)
                    return NotFound();

                penalty.EmployeeId = model.EmployeeId;
                penalty.PenaltyDate = model.PenaltyDate;
                penalty.PenaltyType = model.PenaltyType;
                penalty.PenaltyAmount = model.PenaltyAmount;
                penalty.AttendanceType = model.AttendanceType;
                penalty.PenaltyReason = model.PenaltyReason;

                penalty.ModifiedOn = DateTime.Now;
                penalty.ModifiedBy = userId;

                TempData["success"] = "Penalty updated successfully";
            }
            if (model.PenaltyType == "Amount")
            {
                var temp = _context.PayrollEmployeeDeductions.FirstOrDefault(x => x.Month == model.PenaltyDate.Month && x.Year == model.PenaltyDate.Year && x.EmployeeId == model.EmployeeId && x.PenaltyId == model.Id);
                if (temp != null)
                {
                    temp.Amount = model.PenaltyAmount ?? 0;
                    temp.Year = model.PenaltyDate.Year;
                    temp.Month = model.PenaltyDate.Month;
                    temp.EmployeeId = model.EmployeeId;
                    temp.CreatedDate = DateTime.Now;
                    temp.HeadName = "Penalty";
                    _context.PayrollEmployeeDeductions.Update(temp);
                }
                else
                {
                    var emp = _context.Employees.Include(x => x.EmploymentDetails).FirstOrDefault(x => x.Id == model.EmployeeId);
                    temp = new PayrollEmployeeDeduction
                    {
                        Amount = model.PenaltyAmount ?? 0,
                        Year = model.PenaltyDate.Year,
                        Month = model.PenaltyDate.Month,
                        EmployeeId = model.EmployeeId,
                        CreatedDate = DateTime.Now,
                        HeadName = "Penalty",
                        PenaltyId = model.Id,
                        CompanyId = emp!.EmploymentDetails?.CompanyId ?? 0,
                        LocationId = emp!.EmploymentDetails?.LocationId ?? 0
                    };
                    _context.PayrollEmployeeDeductions.Add(temp);
                }
            }
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var penalty = _context.Penalties.Find(id);
            if (penalty == null)
                return NotFound();

            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            var employees = await _context.Employees
                .Where(e => allowedCompanies.Contains(e.EmploymentDetails.CompanyId)
                         && allowedLocations.Contains(e.EmploymentDetails.LocationId))
                .ToListAsync();

            ViewBag.Employees = employees
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = $"{e.EmployeeCode} - {e.GetFullName().Trim()}"
                })
                .OrderBy(e => e.Text)
                .ToList();

            //ViewBag.Employees = new List<SelectListItem>
            //    {
            //        new SelectListItem
            //        {
            //            Value = "1",
            //            Text = "Mohit"
            //        }
            //    };

            return View("Create", penalty);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var penalty = await _context.Penalties
                .FirstOrDefaultAsync(x => x.Id == id);

            if (penalty == null)
            {
                return NotFound();
            }

            _context.Penalties.Remove(penalty);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Penalty deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

    }
}
