using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class TravelPolicyController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccessHelper;

        private readonly PermissionHelper _permissionHelper;

        public TravelPolicyController(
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
                .Where(p => p.PageName == "Reimbursement Policy")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found.");

            // ✅ Permission checks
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

            
            var accessibleCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var accessibleLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            //       var data = canView
            //   ? await _context.TravelPolicy
            //       .Where(x => accessibleCompanies.Contains(x.Ref_CompanyId))
            //       .Where(x => accessibleLocations.Contains(x.Ref_LocationId))
            //       .Include(x => x.Designation)   //  FIXED
            //       .Include(x => x.Company)
            //       .Include(x => x.Location)
            //       .ToListAsync()
            //: new List<TravelPolicy>();

            //       ViewBag.CanAdd = canAdd;
            //       ViewBag.CanEdit = canEdit;
            //       ViewBag.CanDelete = canDelete;
            //       ViewBag.CanView = canView;

            //       return View(data);
            var data = await _context.Set<TravelPolicyHeader>()
     .Include(x => x.Details)
     .ToListAsync();
            var groupedData = data.Select(header => new TravelPolicyGroupVM
            {
                PolicyId = header.PolicyId,
                PolicyName = header.PolicyName,

                Ref_CompanyId = header.Ref_CompanyId,
                Ref_LocationId = header.Ref_LocationId,

                DesignationId = header.DesignationId,
                SalaryMinRange = header.SalaryMinRange,
                SalaryMaxRange = header.SalaryMaxRange,

                Rows = header.Details.Select(d => new TravelPolicyRowVM
                {
                    Id = d.Id,
                    //PolicyId = d.PolicyId,
                    CityCategoryId = d.CityCategoryId,

                    BreakfastMax = d.BreakfastMax,
                    LunchMax = d.LunchMax,
                    DinnerMax = d.DinnerMax,
                    StayMax = d.StayMax,

                    TwoWheelerRate = d.TwoWheelerRate,
                    FourWheelerRate = d.FourWheelerRate,

                    TravelMax = d.TravelMax,
                    AdvanceAmount = d.AdvanceAmount,

                    IsTrainAllowed = d.IsTrainAllowed,
                    TrainType = d.TrainType,
                    IsFlightAllowed = d.IsFlightAllowed,
                    IsBusAllowed = d.IsBusAllowed
                }).ToList()
            }).ToList();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            return View(groupedData);

        }
        public async Task<IActionResult> Create()
        {
            await BindDropdowns();

            var model = new TravelPolicyVM();

            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> Create(TravelPolicyVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            TravelPolicyHeader header;

            // ================= HEADER UPSERT =================
            if (model.PolicyId == 0)
            {
                header = new TravelPolicyHeader
                {
                    PolicyName = "Expense",
                    Ref_CompanyId = model.Ref_CompanyId,
                    Ref_LocationId = model.Ref_LocationId,
                    EffectiveFrom = model.EffectiveFrom,
                    EffectiveTo = model.EffectiveTo,
                    DesignationId = model.DesignationId,
                    SalaryMinRange = model.SalaryMinRange,
                    SalaryMaxRange = model.SalaryMaxRange
                };

                _context.Add(header);
                await _context.SaveChangesAsync();
            }
            else
            {
                header = await _context.Set<TravelPolicyHeader>()
                    .Include(x => x.Details)
                    .FirstOrDefaultAsync(x => x.PolicyId == model.PolicyId);

                if (header == null) return NotFound();

                // UPDATE HEADER
                header.PolicyName = model.PolicyName;
                header.Ref_CompanyId = model.Ref_CompanyId;
                header.Ref_LocationId = model.Ref_LocationId;
                header.EffectiveFrom = model.EffectiveFrom;
                header.EffectiveTo = model.EffectiveTo;
                header.DesignationId = model.DesignationId;
                header.SalaryMinRange = model.SalaryMinRange;
                header.SalaryMaxRange = model.SalaryMaxRange;
            }

            // ================= DETAILS UPSERT =================
            var existingDetails = await _context.Set<TravelPolicyDetail>()
                .Where(x => x.PolicyId == header.PolicyId)
                .ToListAsync();

            foreach (var row in model.Rows)
            {
                var existing = existingDetails
                    .FirstOrDefault(x => x.CityCategoryId == row.CityCategoryId);

                if (existing != null)
                {
                    // UPDATE
                    existing.BreakfastMax = row.BreakfastMax;
                    existing.LunchMax = row.LunchMax;
                    existing.DinnerMax = row.DinnerMax;
                    existing.StayMax = row.StayMax;

                    existing.TwoWheelerRate = row.TwoWheelerRate;
                    existing.FourWheelerRate = row.FourWheelerRate;

                    existing.TravelMax = row.TravelMax;
                    existing.AdvanceAmount = row.AdvanceAmount;

                    existing.IsTrainAllowed = row.IsTrainAllowed;
                    existing.TrainType = row.TrainType;
                    existing.IsFlightAllowed = row.IsFlightAllowed;
                    existing.IsBusAllowed = row.IsBusAllowed;
                }
                else
                {
                    // INSERT
                    _context.Add(new TravelPolicyDetail
                    {
                        PolicyId = header.PolicyId,
                        CityCategoryId = row.CityCategoryId,

                        BreakfastMax = row.BreakfastMax,
                        LunchMax = row.LunchMax,
                        DinnerMax = row.DinnerMax,
                        StayMax = row.StayMax,

                        TwoWheelerRate = row.TwoWheelerRate,
                        FourWheelerRate = row.FourWheelerRate,

                        TravelMax = row.TravelMax,
                        AdvanceAmount = row.AdvanceAmount,

                        IsTrainAllowed = row.IsTrainAllowed,
                        TrainType = row.TrainType,
                        IsFlightAllowed = row.IsFlightAllowed,
                        IsBusAllowed = row.IsBusAllowed
                    });
                }
            }

            // DELETE REMOVED
            var incomingCategories = model.Rows.Select(x => x.CityCategoryId).ToList();

            var toDelete = existingDetails
                .Where(x => !incomingCategories.Contains(x.CityCategoryId))
                .ToList();

            _context.RemoveRange(toDelete);

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
        private async Task BindDropdowns(int? companyId = null, int? locationId = null)
        {
            ViewBag.Companies = await _context.CompanyMasters
                .Where(x => x.IsActive)
                .Select(x => new SelectListItem
                {
                    Value = x.CompanyId.ToString(),
                    Text = x.CompanyName
                }).ToListAsync();

            if (companyId > 0)
            {
                ViewBag.Locations = await _context.LocationMasters
                    .Where(x => x.Ref_CompanyId == companyId)
                    .Select(x => new SelectListItem
                    {
                        Value = x.LocationId.ToString(),
                        Text = x.LocationName
                    }).ToListAsync();
            }

            // ✅ DESIGNATION BIND
            var data = await _context.DesignationMasters
                .Where(x => x.Ref_CompanyId == companyId &&
                            x.Ref_LocationId == locationId &&
                            x.IsActive)
                .Select(x => new
                {
                    id = x.DesigId,
                    name = x.DesignationName
                }).ToListAsync();

            ViewBag.Designation = data.Select(x => new SelectListItem
            {
                Value = x.id.ToString(),
                Text = x.name
            }).ToList();
        }

        [HttpGet]
        public async Task<JsonResult> GetLocationsByCompany(int companyId)
        {
            var locations = await _context.LocationMasters
                .Where(x => x.Ref_CompanyId == companyId)
                .Select(x => new
                {
                    locationId = x.LocationId,
                    locationName = x.LocationName
                }).ToListAsync();

            return Json(locations);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var header = await _context.Set<TravelPolicyHeader>()
                .Include(x => x.Details)
                .FirstOrDefaultAsync(x => x.PolicyId == id);

            if (header == null) return NotFound();

            var model = new TravelPolicyVM
            {
                PolicyId = header.PolicyId,
                PolicyName = "Expense",
                Ref_CompanyId = header.Ref_CompanyId,
                Ref_LocationId = header.Ref_LocationId,
                EffectiveFrom = header.EffectiveFrom,
                EffectiveTo = header.EffectiveTo,
                DesignationId = header.DesignationId,
                SalaryMinRange = header.SalaryMinRange,
                SalaryMaxRange = header.SalaryMaxRange,

                Rows = header.Details.Select(x => new TravelPolicyRowVM
                {
                    Id = x.Id,
                    CityCategoryId = x.CityCategoryId,
                    BreakfastMax = x.BreakfastMax,
                    LunchMax = x.LunchMax,
                    DinnerMax = x.DinnerMax,
                    StayMax = x.StayMax,
                    TwoWheelerRate = x.TwoWheelerRate,
                    FourWheelerRate = x.FourWheelerRate,
                    TravelMax = x.TravelMax,
                    AdvanceAmount = x.AdvanceAmount,
                    IsTrainAllowed = x.IsTrainAllowed,
                    TrainType = x.TrainType,
                    IsFlightAllowed = x.IsFlightAllowed,
                    IsBusAllowed = x.IsBusAllowed
                }).ToList()
            };

            //  VERY IMPORTANT
            await BindDropdowns(header.Ref_CompanyId, header.Ref_LocationId);

            return View("Create", model);
        }
        [HttpGet]
        public async Task<JsonResult> GetEmployeeCategory(int companyId, int locationId)
        {
            var data = await _context.DesignationMasters
                .Where(x => x.Ref_CompanyId == companyId && x.Ref_LocationId == locationId)
                .Select(x => new
                {
                    id = x.DesigId,
                    name = x.DesignationName
                }).ToListAsync();

            return Json(data);
        }
    }
}
