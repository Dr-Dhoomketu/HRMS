using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class LoanPolicyController : Controller
    {
        private readonly HRMSDbContext _context;

        private readonly UserAccessHelper _userAccessHelper;

        private readonly PermissionHelper _permissionHelper;

        public LoanPolicyController(
            HRMSDbContext context,
            UserAccessHelper userAccessHelper,
            PermissionHelper permissionHelper)
        {
            _context = context;
            _userAccessHelper = userAccessHelper;
            _permissionHelper = permissionHelper;
        }
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Loan Policy")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found.");

            //  PERMISSIONS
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

            var accessibleCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var accessibleLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            var data = canView
                ? await _context.LoanPolicySetup
                    .Where(x => accessibleCompanies.Contains(x.CompanyId))
                    .Where(x => accessibleLocations.Contains(x.LocationId ?? 0))
                    .Include(x => x.Company)
                    .Include(x => x.Location)
                    .Include(x => x.Category)
                    .Include(x => x.LoanType)
                    .ToListAsync()
                : new List<LoanPolicySetup>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;

            return View(data);
        }

        public async Task<IActionResult> Create(int? id)
        {
            LoanPolicySetup model = new LoanPolicySetup();

            if (id != null)
            {
                model = await _context.LoanPolicySetup
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (model == null)
                    return NotFound();
            }

            await BindDropdowns(model.CompanyId, model.LocationId);

            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> Create(LoanPolicySetup model)
        {
            model.LocationIds = model.LocationIds?
     .Where(x => x != 0)
     .ToList() ?? new List<int>();

            if (model.LocationIds == null || !model.LocationIds.Any())
            {
                ModelState.AddModelError(
                    "LocationIds",
                    "Please select at least one location.");
            }
            if (!ModelState.IsValid)
            {
                await BindDropdowns(model.CompanyId, model.LocationId);
                return View(model);
            }

            string username = User.Identity?.Name ?? "";

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username);

            int userId = user?.Id ?? 0;

            bool isAllLocation =
                model.LocationIds == null ||
                !model.LocationIds.Any();

            // ================= UPDATE =================
            if (model.Id > 0)
            {
                var existing = await _context.LoanPolicySetup
                    .FirstOrDefaultAsync(x => x.Id == model.Id);

                if (existing == null)
                    return NotFound();

                bool duplicateExists = await _context.LoanPolicySetup.AnyAsync(x =>

                    x.Id != model.Id &&

                    x.CompanyId == model.CompanyId &&
                    x.CategoryId == model.CategoryId &&
                    x.LoanTypeId == model.LoanTypeId &&
                    x.IsActive == model.IsActive &&

                    (
                        x.LocationId == existing.LocationId
                        ||
                        x.LocationId == null
                        ||
                        existing.LocationId == null
                    )
                );

                if (duplicateExists)
                {
                    TempData["Error"] =
                        "Policy already exists for same Company, Location, Category and Loan Type.";

                    // IMPORTANT
                    model.LocationId = model.LocationIds.FirstOrDefault();

                    await BindDropdowns(model.CompanyId, model.LocationId);

                    ViewBag.SelectedLocations = model.LocationIds;

                    return View(model);
                }

                existing.CompanyId = model.CompanyId;
                existing.LocationId = model.LocationId;
                existing.CategoryId = model.CategoryId;
                existing.LoanTypeId = model.LoanTypeId;
                existing.MaximumLoanAmount = model.MaximumLoanAmount;
                existing.MinServiceMonths = model.MinServiceMonths;
                existing.GapBetweenLoansMonths = model.GapBetweenLoansMonths;
                existing.DefaultInterestRate = model.DefaultInterestRate;
                existing.IsActive = model.IsActive;
                existing.ModifyBy = userId;
                existing.ModifyDate = DateTime.Now;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Policy updated successfully.";

                return RedirectToAction("Index");
            }

            // ================= INSERT =================

            // ALL LOCATIONS
            if (isAllLocation)
            {
                bool duplicateAll = await _context.LoanPolicySetup.AnyAsync(x =>

                    x.CompanyId == model.CompanyId &&
                    x.CategoryId == model.CategoryId &&
                    x.LoanTypeId == model.LoanTypeId &&
                    x.IsActive
                );
                if (duplicateAll)
                {
                    TempData["Error"] =
                        "Policy already exists for all/some locations.";

                    model.LocationId = model.LocationIds.FirstOrDefault();

                    await BindDropdowns(model.CompanyId, model.LocationId);

                    ViewBag.SelectedLocations = model.LocationIds;

                    return View(model);
                }
                model.LocationId = null;
                model.CreatedBy = userId;
                model.CreatedDate = DateTime.Now;

                _context.LoanPolicySetup.Add(model);
            }
            else
            {
                foreach (var locationId in model.LocationIds)
                {
                    bool duplicate = await _context.LoanPolicySetup.AnyAsync(x =>

                        x.CompanyId == model.CompanyId &&
                        x.CategoryId == model.CategoryId &&
                        x.LoanTypeId == model.LoanTypeId &&
                        x.IsActive &&

                        (
                            x.LocationId == locationId
                            ||
                            x.LocationId == null
                        )
                    );

                    if (duplicate)
                    {
                        var locationName = await _context.LocationMasters
                            .Where(x => x.LocationId == locationId)
                            .Select(x => x.LocationName)
                            .FirstOrDefaultAsync();

                        TempData["Error"] =
                            $"Policy already exists for location : {locationName}";

                        // IMPORTANT
                        model.LocationId = locationId;

                        await BindDropdowns(model.CompanyId, model.LocationId);

                        ViewBag.SelectedLocations = model.LocationIds;

                        return View(model);
                    }

                    var entity = new LoanPolicySetup
                    {
                        CompanyId = model.CompanyId,
                        LocationId = locationId,
                        CategoryId = model.CategoryId,
                        LoanTypeId = model.LoanTypeId,
                        MaximumLoanAmount = model.MaximumLoanAmount,
                        MinServiceMonths = model.MinServiceMonths,
                        GapBetweenLoansMonths = model.GapBetweenLoansMonths,
                        DefaultInterestRate = model.DefaultInterestRate,
                        IsActive = model.IsActive,
                        CreatedBy = userId,
                        CreatedDate = DateTime.Now
                    };

                    _context.LoanPolicySetup.Add(entity);
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Loan policy saved successfully.";

            return RedirectToAction("Index");
        }
        //[HttpPost]
        //public async Task<IActionResult> Create(LoanPolicySetup model)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        await BindDropdowns(model.CompanyId, model.LocationId);
        //        return View(model);
        //    }
        //    string username = User.Identity?.Name ?? "";

        //    var user = await _context.Users
        //        .FirstOrDefaultAsync(u => u.Username == username);

        //    int userId = user?.Id ?? 0;
        //    if (model.Id == 0)
        //    {
        //        // INSERT
        //        model.CreatedBy = userId;
        //        model.CreatedDate = DateTime.Now;
        //        _context.Add(model);
        //    }
        //    else
        //    {
        //        // UPDATE
        //        var existing = await _context.LoanPolicySetup
        //            .FirstOrDefaultAsync(x => x.Id == model.Id);

        //        if (existing == null)
        //            return NotFound();

        //        existing.CompanyId = model.CompanyId;
        //        existing.LocationId = model.LocationId;
        //        existing.CategoryId = model.CategoryId;
        //        existing.LoanTypeId = model.LoanTypeId;
        //        existing.MaximumLoanAmount = model.MaximumLoanAmount;
        //        existing.MinServiceMonths = model.MinServiceMonths;
        //        existing.GapBetweenLoansMonths = model.GapBetweenLoansMonths;
        //        existing.DefaultInterestRate = model.DefaultInterestRate;
        //        existing.IsActive = model.IsActive;
        //        existing.ModifyBy = userId;
        //        existing.ModifyDate = DateTime.Now;
        //    }

        //    await _context.SaveChangesAsync();

        //    return RedirectToAction("Index");
        //}

        private async Task BindDropdowns(int? companyId = null, int? locationId = null)
        {
            var accessibleCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var accessibleLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            // ================= COMPANY =================
            ViewBag.Companies = await _context.CompanyMasters
                .Where(x => x.IsActive && accessibleCompanies.Contains(x.CompanyId))
                .Select(x => new SelectListItem
                {
                    Value = x.CompanyId.ToString(),
                    Text = x.CompanyName
                }).ToListAsync();

            // ================= LOCATION =================
            ViewBag.Locations = new List<SelectListItem>();

            if (companyId > 0)
            {
                ViewBag.Locations = await _context.LocationMasters
                    .Where(x => x.Ref_CompanyId == companyId &&
                                accessibleLocations.Contains(x.LocationId))
                    .Select(x => new SelectListItem
                    {
                        Value = x.LocationId.ToString(),
                        Text = x.LocationName
                    }).ToListAsync();
            }

            // ================= CATEGORY =================
            ViewBag.Categories = new List<SelectListItem>();

            if (companyId > 0 && locationId > 0)
            {
                ViewBag.Categories = await _context.CategoryMasters
                    .Where(x => x.Ref_CompanyId == companyId &&
                                x.Ref_LocationId == locationId &&
                                x.IsActive)
                    .Select(x => new SelectListItem
                    {
                        Value = x.CategoryId.ToString(),
                        Text = x.CategoryName
                    }).ToListAsync();
            }

            // ================= LOAN TYPE =================
            var loanLookupId = await _context.Lookups
                .Where(x => x.LookupName == "Loan and Advance" && x.Status)
                .Select(x => x.id)
                .FirstOrDefaultAsync();

            ViewBag.LoanTypes = await _context.LookupDetails
                .Where(x => x.RefLookupId == loanLookupId && x.Status)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.DetailName
                }).ToListAsync();
        }
        // ================= AJAX =================
        [HttpGet]
        public async Task<JsonResult> GetLocationsByCompany(int companyId)
        {
            var accessibleLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            var data = await _context.LocationMasters
                .Where(x => x.Ref_CompanyId == companyId &&
                            accessibleLocations.Contains(x.LocationId))
                .Select(x => new
                {
                    locationId = x.LocationId,
                    locationName = x.LocationName
                }).ToListAsync();

            return Json(data);
        }
        [HttpGet]
        public async Task<JsonResult> GetCategories(int companyId, int locationId)
        {
            var accessibleLocations =
                await _userAccessHelper.GetAccessibleLocationsAsync();

            var data = await _context.CategoryMasters
                .Where(x =>
                    x.Ref_CompanyId == companyId &&
                    x.Ref_LocationId == locationId &&
                    x.IsActive &&

                    // ONLY EMPLOYEE CATEGORY
                    x.CategoryType == "Employee" &&

                    accessibleLocations.Contains(locationId)
                )
                .Select(x => new
                {
                    id = x.CategoryId,
                    name = x.CategoryName
                })
                .ToListAsync();

            return Json(data);
        }
        [HttpPost]
        public async Task<JsonResult> Delete(int id)
        {
            try
            {
                // ================= PERMISSION =================
                var pageId = await _context.Pages
                    .Where(p => p.PageName == "Loan Policy")
                    .Select(p => p.PageID)
                    .FirstOrDefaultAsync();

                var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
                var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

                if (!canDelete && !canFullAccess)
                    return Json(new { success = false, message = "No permission" });

                // ================= FIND RECORD =================
                var data = await _context.LoanPolicySetup
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (data == null)
                    return Json(new { success = false, message = "Record not found" });

                // ================= ACCESS CONTROL =================
                var accessibleCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
                var accessibleLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

                if (!accessibleCompanies.Contains(data.CompanyId) ||
                    !accessibleLocations.Contains(data.LocationId ?? 0))
                {
                    return Json(new { success = false, message = "Unauthorized access" });
                }

                // ================= DELETE =================
                _context.LoanPolicySetup.Remove(data);
                await _context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
