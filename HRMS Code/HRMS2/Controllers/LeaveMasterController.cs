
using HRMS2.Data;

using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace HRMS2.Controllers
{
    public class LeaveMasterController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;

        // 🔥 Add this
        private readonly UserAccessHelper _userAccess;

        public LeaveMasterController(
            PermissionHelper permissionHelper,
            HRMSDbContext context,
            UserAccessHelper userAccess)   // <-- Add here
        {
            _permissionHelper = permissionHelper;
            _context = context;
            _userAccess = userAccess;      // <-- Save here
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Leave Policy")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found in database.");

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

            // 🔥 APPLY USER ACCESS (Same as Expense & Designation)
            var allowedCompanies = await _userAccess.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccess.GetAccessibleLocationsAsync();

            var leaves = canView
     ? await _context.LeaveMasters
         .Where(l => allowedCompanies.Contains(l.Ref_CompanyId))
         .Where(l => allowedLocations.Contains(l.Ref_LocationId))
         .ToListAsync()
     : new List<LeaveMaster>();

            // 🔥 Convert IDs → Names
            var lookupDetails = await _context.LookupDetails.ToListAsync();

            foreach (var leave in leaves)
            {
                // LeaveName
                leave.LeaveNameText = lookupDetails
                    .FirstOrDefault(ld => ld.Id == leave.LeaveName)?.DetailName;

                // LeaveType
                if (!string.IsNullOrEmpty(leave.LeaveType))
                {
                    var ids = leave.LeaveType.Split(',');
                    leave.LeaveTypeText = string.Join(", ",
                        lookupDetails
                            .Where(ld => ids.Contains(ld.Id.ToString()))
                            .Select(ld => ld.DetailName));
                }
            }

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;

            return View(leaves);
        }




        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await BindLeaveDropdowns();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LeaveMaster leave)
        {
            if (!ModelState.IsValid)
            {
                await BindLeaveDropdowns(leave);   // THIS preserves dropdown values
                return View(leave);               // THIS preserves entered data
            }

            // Duplicate check (active only)
            bool alreadyExists = await _context.LeaveMasters.AnyAsync(l =>
                l.Ref_CompanyId == leave.Ref_CompanyId &&
                l.Ref_LocationId == leave.Ref_LocationId &&
                l.Ref_CategoryId == leave.Ref_CategoryId &&
                l.LeaveName == leave.LeaveName &&
                l.IsActive
            );

            if (alreadyExists)
            {
                ModelState.AddModelError("", "Leave already exists.");
                await BindLeaveDropdowns(leave);
                return View(leave);
            }

            if (leave.SelectedLeaveTypes != null && leave.SelectedLeaveTypes.Any())
            {
                leave.LeaveType = string.Join(",", leave.SelectedLeaveTypes);
            }

            leave.CreatedDate = DateTime.Now;
            leave.CreatedBy = 1;
            leave.IsActive = true;

            _context.LeaveMasters.Add(leave);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Leave saved successfully!";
            return RedirectToAction(nameof(Index));
        }






        [HttpGet]

        public async Task<JsonResult> GetLocationsByCompany(int companyId)
        {
            //  Get only allowed locations for this user under the selected company
            var allowedLocations = await _userAccess.GetAccessibleLocationsAsync(companyId);

            var locations = await _context.LocationMasters
                .Where(l => l.Ref_CompanyId == companyId)
                .Where(l => allowedLocations.Contains(l.LocationId))
                .Select(l => new { locationId = l.LocationId, locationName = l.LocationName })
                .ToListAsync();

            return Json(locations);
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var leave = await _context.LeaveMasters.FirstOrDefaultAsync(l => l.LeaveId == id);
            if (leave == null)
                return NotFound();

            var allowedCompanies = await _userAccess.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccess.GetAccessibleLocationsAsync(leave.Ref_CompanyId);

            ViewBag.Companies = _context.CompanyMasters
                .Where(c => allowedCompanies.Contains(c.CompanyId))
                .ToList();

            ViewBag.Locations = _context.LocationMasters
                .Where(l => allowedLocations.Contains(l.LocationId))
                .ToList();

            // ViewBag.Categories = _context.CategoryMasters.ToList();
            ViewBag.Categories = await _context.CategoryMasters
     .Where(c => c.Ref_CompanyId == leave.Ref_CompanyId
              && c.Ref_LocationId == leave.Ref_LocationId
              && c.CategoryType == "Employee")
     .ToListAsync();
            BindDropdowns();

            if (!string.IsNullOrEmpty(leave.LeaveType))
                leave.SelectedLeaveTypes = leave.LeaveType.Split(',').ToList();

            return View(leave);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(LeaveMaster leave, string[] LeaveCycle)
        {
            if (ModelState.IsValid)
            {
                var existingLeave = await _context.LeaveMasters
                    .FirstOrDefaultAsync(l => l.LeaveId == leave.LeaveId);

                if (existingLeave == null)
                {
                    return NotFound();
                }

                // ✅ 1️⃣ Handle LeaveCycle (checkbox group)
                existingLeave.LeaveCycle = LeaveCycle != null && LeaveCycle.Any()
                    ? string.Join(",", LeaveCycle)
                    : string.Empty;

                // ✅ 2️⃣ Handle LeaveType (multi-select dropdown)
                existingLeave.LeaveType = leave.SelectedLeaveTypes != null && leave.SelectedLeaveTypes.Any()
                    ? string.Join(",", leave.SelectedLeaveTypes)
                    : string.Empty;

                // ✅ 3️⃣ Update all remaining fields
                existingLeave.Ref_CompanyId = leave.Ref_CompanyId;
                existingLeave.Ref_LocationId = leave.Ref_LocationId;
                existingLeave.Ref_CategoryId = leave.Ref_CategoryId;
                existingLeave.LeaveName = leave.LeaveName;
                existingLeave.LeaveCount = leave.LeaveCount;
                existingLeave.MaxLeavesOneTime = leave.MaxLeavesOneTime;
                existingLeave.HalfDayApplicable = leave.HalfDayApplicable;
                existingLeave.ClubbingOfLeaves = leave.ClubbingOfLeaves;
                existingLeave.CarryForward = leave.CarryForward;
                existingLeave.LeaveAccumulationLimit = leave.LeaveAccumulationLimit;
                existingLeave.LeaveEncashment = leave.LeaveEncashment;
                existingLeave.AdvanceLeavesProbation = leave.AdvanceLeavesProbation;
                existingLeave.AdvanceLeavesNotice = leave.AdvanceLeavesNotice;
                existingLeave.LapseDays = leave.LapseDays;
                existingLeave.NegativeBalanceAllow = leave.NegativeBalanceAllow;
                existingLeave.IsActive = leave.IsActive;
                existingLeave.FromDate = leave.FromDate;
                existingLeave.ToDate = leave.ToDate;
                existingLeave.CycleInYears = leave.CycleInYears;
                // ✅ 4️⃣ System fields
                existingLeave.ModifiedDate = DateTime.Now;
                existingLeave.ModifiedBy = 1; // Replace with actual logged-in user ID if available

                // ✅ 5️⃣ Save changes
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Leave updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            // If validation fails — reload dropdowns
            ViewBag.Companies = _context.CompanyMasters.ToList();
            ViewBag.Categories = _context.CategoryMasters.ToList();
            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == leave.Ref_CompanyId)
                .ToList();

            BindDropdowns();
            return View(leave);
        }

        [HttpPost("LeaveMaster/Delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var leave = await _context.LeaveMasters.FindAsync(id);
            if (leave == null)
                return Json(new { success = false, message = "Leave not found." });

            _context.LeaveMasters.Remove(leave);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Leave deleted successfully." });
        }

        [HttpGet]
        public async Task<JsonResult> GetCategories(int companyId, int locationId)
        {
            var categories = await _context.CategoryMasters
        .Where(c => c.Ref_CompanyId == companyId
                 && c.Ref_LocationId == locationId
                 && c.CategoryType == "Employee"
                 && c.IsActive == true)
        .Select(c => new
        {
            categoryId = c.CategoryId,
            categoryName = c.CategoryName
        })
        .ToListAsync();

            return Json(categories);
        }


        private List<SelectListItem> GetLookupOptionsByCode(string code)
        {
            var lookup = _context.Lookups
                .FirstOrDefault(l => l.LookupCode == code && l.Status);

            if (lookup == null)
                return new List<SelectListItem>();

            return _context.LookupDetails
                .Where(ld => ld.RefLookupId == lookup.id && ld.Status)
                .OrderBy(ld => ld.DetailName)
                .Select(ld => new SelectListItem
                {
                    Value = ld.Id.ToString(),
                    Text = ld.DetailName
                })
                .ToList();
        }
        private List<SelectListItem> GetLookupOptionsByCodes(string[] codes)
        {
            return _context.Lookups
                .Where(l => codes.Contains(l.LookupCode) && l.Status)
                .Join(_context.LookupDetails,
                      l => l.id,
                      d => d.RefLookupId,
                      (l, d) => d)
                .Where(d => d.Status)
                .OrderBy(d => d.DetailName)
                .Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = d.DetailName
                })
                .ToList();
        }
        private void BindDropdowns()
        {
            ViewBag.LeaveTypes = GetLookupOptionsByCodes(new[] { "LKP0012", "LKP0020" });
            ViewBag.LeaveNames = ViewBag.LeaveTypes;   // same combined dropdown

            ViewBag.EncashmentBasedOn = GetLookupOptionsByCode("LKP0013");
            ViewBag.YesNoList = new List<SelectListItem>
                {
                    new SelectListItem { Value = "true", Text = "Yes" },
                    new SelectListItem { Value = "false", Text = "No" }
                };
        }


        private async Task BindLeaveDropdowns(LeaveMaster? model = null)
        {
            int selectedCompany = model?.Ref_CompanyId ?? 0;

            // Allowed Companies (User Access)
            var allowedCompanies = await _userAccess.GetAccessibleCompaniesAsync();

            var companies = await _context.CompanyMasters
                .Where(c => allowedCompanies.Contains(c.CompanyId))
                .OrderBy(c => c.CompanyName)
                .ToListAsync();

            ViewBag.Companies = companies
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName,
                }).ToList();


            // Allowed Locations under selected company
            List<LocationMaster> locations = new();

            var allowedLocations = await _userAccess.GetAccessibleLocationsAsync(selectedCompany);
            if (selectedCompany != 0)
            {

                locations = await _context.LocationMasters
                    .Where(l => l.Ref_CompanyId == selectedCompany)
                    .Where(l => allowedLocations.Contains(l.LocationId))
                    .OrderBy(l => l.LocationName)
                    .ToListAsync();
            }
            else
            {
                locations = await _context.LocationMasters
                    .Where(l => l.Ref_CompanyId == companies.First().CompanyId)
                    .Where(l => allowedLocations.Contains(l.LocationId))
                    .OrderBy(l => l.LocationName)
                    .ToListAsync();
            }
            ViewBag.Locations = locations
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                }).ToList();

            //Category List
            ViewBag.Categories = await _context.CategoryMasters
                 .Where(c => c.CategoryType == "Employee")
                .Where(c => c.IsActive == true)
                .Select(c => new SelectListItem
                {
                    Value = c.CategoryId.ToString(),
                    Text = c.CategoryName,
                }).ToListAsync();
            BindDropdowns(); // your original lookup function
        }


    }
}

