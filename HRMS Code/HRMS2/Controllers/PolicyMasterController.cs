
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;

namespace HRMS2.Controllers
{
    [Authorize]
    public class PolicyMasterController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly PermissionHelper _permissionHelper;
        private readonly UserAccessHelper _userAccessHelper;
        private readonly AttendancePolicyService _attendancePolicyService;

        public PolicyMasterController(
            HRMSDbContext context,
            PermissionHelper permissionHelper,
            UserAccessHelper userAccessHelper,
            AttendancePolicyService attendancePolicyService)
        {
            _context = context;
            _permissionHelper = permissionHelper;
            _userAccessHelper = userAccessHelper;
            _attendancePolicyService = attendancePolicyService;
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Policy")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
            }

            // Check Permissions
            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

            if (canNoAccess)
                return RedirectToAction("AccessDenied", "Login");

            if (canFullAccess)
                canView = canAdd = canEdit = canDelete = true;
            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            var policies = await _context.PolicyMasters
                .Include(p => p.Company)
                .Include(p => p.Location)
                .Where(p => allowedCompanies.Contains(p.Ref_CompanyId))
                .Where(p => allowedLocations.Contains(p.Ref_LocationId))
                .ToListAsync();



            ViewBag.CanAdd = canAdd;
            //await using var _Db = Db.CreateDbContext();

            //ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;

            return View(policies);
        }


        // -------------------- GET LOCATIONS --------------------
        [HttpGet]
        public async Task<JsonResult> GetLocationsByCompany(int companyId)
        {
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync(companyId);

            var locations = await _context.LocationMasters
                .Where(l => l.IsActive && l.Ref_CompanyId == companyId)
                .Where(l => allowedLocations.Contains(l.LocationId))
                .Select(l => new
                {
                    locationId = l.LocationId,
                    locationName = l.LocationName
                })
                .ToListAsync();

            return Json(locations);
        }

        // -------------------- CREATE GET --------------------
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await BindDropdowns();
            var model = new PolicyMaster
            {
                PolicyCode = GeneratePolicyCode(),
                IsActive = true,
                FromDate = DateTime.Now
            };
            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PolicyMaster model)

        {
            // Mandatory dropdowns
            if (model.Ref_CompanyId <= 0)
                ModelState.AddModelError("Ref_CompanyId", "Company is required");

            if (model.Ref_LocationId <= 0)
                ModelState.AddModelError("Ref_LocationId", "Location is required");

            if (string.IsNullOrWhiteSpace(model.PolicyName))
                ModelState.AddModelError("PolicyName", "Policy Name is required");

            if (string.IsNullOrWhiteSpace(model.PolicyType))
                ModelState.AddModelError("PolicyType", "Policy Type is required");


            ValidatePolicyDates(model);

            //if (!ModelState.IsValid)
            //{
            //    BindDropdowns(model.Ref_CompanyId, model.Ref_LocationId);
            //    return View(model); 
            //}
            bool policyExists = await _context.PolicyMasters.AnyAsync(p =>
                p.Ref_CompanyId == model.Ref_CompanyId &&
                p.Ref_LocationId == model.Ref_LocationId && p.PolicyCode == model.PolicyCode
            );

            if (policyExists)
            {
                ModelState.AddModelError("",
                    "Policy already exists for the selected Company and Location.");

                await BindDropdowns(model.Ref_CompanyId, model.Ref_LocationId);
                return View(model);
            }

            model.CreatedDate = DateTime.Now;
            _context.PolicyMasters.Add(model);
            await _context.SaveChangesAsync();

            if (model.Conditions != null)
            {
                foreach (var cond in model.Conditions)
                {
                    cond.PolicyId = model.PolicyId;
                    _context.PolicyConditions.Add(cond);
                }
                _context.SaveChanges();
            }

            return RedirectToAction("List");
        }

        // -------------------- EDIT GET --------------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _context.PolicyMasters
                .Include(p => p.Company)
                .Include(p => p.Location)
                .FirstOrDefaultAsync(p => p.PolicyId == id);

            if (model == null)
                return NotFound();

            model.Conditions = await _context.PolicyConditions
                .Where(c => c.PolicyId == id)
                .ToListAsync();

            await BindDropdowns(model.Ref_CompanyId, model.Ref_LocationId);

            return View(model);
        }

        // -------------------- EDIT POST --------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(PolicyMaster model, string DeletedConditionIds)
        {
            // FIX: Remove this key so MVC does NOT validate it
            ModelState.Remove("DeletedConditionIds");
            ValidatePolicyDates(model);
            if (model.Conditions == null)
                model.Conditions = new List<PolicyCondition>();

            model.Conditions = model.Conditions
                .Where(c => !string.IsNullOrWhiteSpace(c.SelectionCriteria))
                .ToList();

            // Check duplicates
            var duplicateGroups = model.Conditions
              //.GroupBy(x => new { x.SelectionCriteria, x.Days, x.MinRange, x.MaxRange })
              .GroupBy(x => new
              {
                  x.PolicyTypeHours,
                  x.SelectionCriteria,
                  x.Days,
                  x.MinRange,
                  x.MaxRange
              })


                .Where(g => g.Count() > 1)
                .ToList();

            if (duplicateGroups.Any())
            {
                ModelState.AddModelError("", "Dupicate policy condition exists!.");
            }

            if (!ModelState.IsValid || duplicateGroups.Any())
            {
                BindDropdowns(model.Ref_CompanyId, model.Ref_LocationId);
                return View(model);
            }

            var existing = _context.PolicyMasters
                .FirstOrDefault(p => p.PolicyId == model.PolicyId);

            if (existing == null)
                return NotFound();

            // Update
            existing.Ref_CompanyId = model.Ref_CompanyId;
            existing.Ref_LocationId = model.Ref_LocationId;
            existing.PolicyName = model.PolicyName;
            existing.PolicyType = model.PolicyType;
            existing.Description = model.Description;
            existing.EffectiveFrom = model.EffectiveFrom;
            existing.EffectiveTo = model.EffectiveTo;
            existing.FromDate = model.FromDate;
            existing.ToDate = model.ToDate;
            existing.IsActive = model.IsActive;
            existing.ModifiedDate = DateTime.Now;

            _context.PolicyMasters.Update(existing);

            // Delete removed condition rows
            if (!string.IsNullOrEmpty(DeletedConditionIds))
            {
                var ids = DeletedConditionIds.TrimEnd(',')
                    .Split(',')
                    .Select(int.Parse)
                    .ToList();

                var toDelete = _context.PolicyConditions
                    .Where(c => ids.Contains(c.ConditionId))
                    .ToList();

                _context.PolicyConditions.RemoveRange(toDelete);
            }

            // Add / Update rows
            foreach (var cond in model.Conditions)
            {
                cond.PolicyId = existing.PolicyId;

                if (cond.ConditionId > 0)
                    _context.PolicyConditions.Update(cond);
                else
                    _context.PolicyConditions.Add(cond);
            }

            _context.SaveChanges();

            return RedirectToAction("List");
        }

        private async Task BindDropdowns(int? selectedCompany = null, int? selectedLocation = null)
        {
            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();

            ViewBag.Companies = await _context.CompanyMasters
                .Where(c => c.IsActive && allowedCompanies.Contains(c.CompanyId))
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName,
                    Selected = selectedCompany == c.CompanyId
                })
                .ToListAsync();

            if (selectedCompany > 0)
            {
                var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync(selectedCompany.Value);

                ViewBag.Locations = await _context.LocationMasters
                    .Where(l => l.IsActive && l.Ref_CompanyId == selectedCompany)
                    .Where(l => allowedLocations.Contains(l.LocationId))
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName,
                        Selected = selectedLocation == l.LocationId
                    })
                    .ToListAsync();
            }
            else
            {
                ViewBag.Locations = new List<SelectListItem>();
            }
        }

        private void ValidatePolicyDates(PolicyMaster model)
        {
            if (model.EffectiveFrom == default)
            {
                ModelState.AddModelError("EffectiveFrom", "Effective From date is required.");
                return;
            }

            if (model.EffectiveFrom.Year < 1900 || model.EffectiveFrom.Year > 2100)
            {
                ModelState.AddModelError("EffectiveFrom", "Invalid Effective From year.");
            }

            if (!model.EffectiveTo.HasValue)
            {
                ModelState.AddModelError("EffectiveTo", "Effective To date is required.");
                return;
            }

            if (model.EffectiveTo.Value.Year < 1900 || model.EffectiveTo.Value.Year > 2100)
            {
                ModelState.AddModelError("EffectiveTo", "Invalid Effective To year.");
            }

            if (model.EffectiveTo < model.EffectiveFrom)
            {
                ModelState.AddModelError("EffectiveTo", "Effective To must be after Effective From.");
            }
        }


        // -------------------- GENERATE POLICY CODE --------------------
        private string GeneratePolicyCode()
        {
            var last = _context.PolicyMasters.OrderByDescending(x => x.PolicyId).FirstOrDefault();
            int next = (last != null && int.TryParse(last.PolicyCode.Substring(3), out int num)) ? num + 1 : 1;
            return $"POL{next:D4}";
        }

        [HttpGet]
        public async Task<IActionResult> GetRequestDetailsByPolicyAsync(string attType, string empCode, DateTime? fromDate, DateTime? toDate)
        {
            var f = fromDate ?? DateTime.Today;
            var t = toDate ?? DateTime.Today;

            var result = await _attendancePolicyService.GetApplicablePolicyAsync(attType, empCode, f, t);

            return Json(new { success = true, data = result });
        }

    }
}



