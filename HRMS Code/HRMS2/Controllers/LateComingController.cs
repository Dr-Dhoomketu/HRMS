using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class LateComingController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly IDropdownService _dps;
        private readonly IGraceService _graceService;
        public LateComingController(HRMSDbContext db, IDropdownService dps, IGraceService graceService)
        {
            _db = db;
            _dps = dps;
            _graceService = graceService;
        }

        public IActionResult Grace()
        {
            var gracePeriods = _db.GracePeriods.Include(x => x.Employee).ToList();
            return View(gracePeriods);
        }
        public IActionResult Test()
        {
            var grace = _db.LateComingPolicies
                .Include(x => x.LeavePriorities)
                .FirstOrDefault();
            return Json(grace);
        }

        public IActionResult Index()
        {
            ViewBag.CanAdd = true;
            ViewBag.CanEdit = true;
            var policies = _db.LateComingPolicies.Include(x => x.Company).Include(x => x.Location).Include(x => x.CategoryBinds).ToList();
            return View(policies);
        }

        public async Task<IActionResult> Upsert(int? id)
        {
            LateComingPolicy? model;

            if (id == null || id == 0)
            {
                model = new LateComingPolicy
                {
                    FromDate = DateOnly.FromDateTime(DateTime.Now),
                    Status = true,
                    TempGraceEnabled = false,
                    HLFStatus = false,
                    LeaveDeductionStatus = false,
                    PolicyType = "Monthly"
                };
            }
            else
            {
                model = await _db.LateComingPolicies
                    .Include(x => x.CategoryBinds)
                    .Include(x => x.LeavePriorities)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (model == null)
                    return NotFound();

                ViewBag.Locations = await _dps.GetLocationSelectList(model.CompanyId);
                ViewBag.Categories = await _dps.GetCategorySelectList(model.LocationId, "Employee");
            }

            ViewBag.Companies = await _dps.GetCompanySelectList();

            var leaves = await _dps.GetLookupSelectListId("LKP0012");

            // reorder leaves
            if (model.LeavePriorities != null && model.LeavePriorities.Any())
            {
                leaves = leaves
                    .OrderBy(l =>
                    {
                        int leaveId = int.Parse(l.Value); // 🔥 convert string → int

                        var match = model.LeavePriorities
                            .FirstOrDefault(p => p.LeaveTypeId == leaveId);

                        return match?.PriorityOrder ?? int.MaxValue;
                    })
                    .ToList();
            }

            ViewBag.Leaves = leaves;

            // ================= EDIT MODE DATA =================
            ViewBag.SelectedCategoryIds = model.CategoryBinds?
                .Select(x => x.CategoryId)
                .ToList() ?? new List<int>();

            ViewBag.SelectedLeaves = model.LeavePriorities?
                .Select(x => x.LeaveTypeId ?? 0)
                .ToList() ?? new List<int>();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(LateComingPolicy model, List<int> SelectedCategoryIds, string LeavePriorityData)
        {
            using var transaction = await _db.Database.BeginTransactionAsync();

            try
            {
                List<LeavePriorityDTO> priorities = new();

                if (!string.IsNullOrEmpty(LeavePriorityData))
                {
                    priorities = System.Text.Json.JsonSerializer.Deserialize<List<LeavePriorityDTO>>(LeavePriorityData);
                }

                if (model.Id == 0) // Create
                {
                    _db.LateComingPolicies.Add(model);
                    await _db.SaveChangesAsync(); // get Id
                }
                else // Update
                {
                    var existing = await _db.LateComingPolicies
                        .Include(x => x.CategoryBinds)
                        .Include(x => x.LeavePriorities)
                        .FirstOrDefaultAsync(x => x.Id == model.Id);

                    if (existing == null)
                        return NotFound();

                    _db.Entry(existing).CurrentValues.SetValues(model);

                    _db.LateComingPolicyCategoryBinds.RemoveRange(existing.CategoryBinds);
                    _db.LateComingPolicyLeavePriorities.RemoveRange(existing.LeavePriorities);

                    await _db.SaveChangesAsync();
                }

                if (SelectedCategoryIds != null && SelectedCategoryIds.Any())
                {
                    var categoryBinds = SelectedCategoryIds.Select(catId => new LateComingPolicyCategoryBind
                    {
                        LateComingPolicyId = model.Id,
                        CategoryId = catId
                    }).ToList();

                    _db.LateComingPolicyCategoryBinds.AddRange(categoryBinds);
                }

                if (priorities != null && priorities.Any())
                {
                    var leaveEntities = priorities.Select(p => new LateComingPolicyLeavePriority
                    {
                        LateComingPolicyId = model.Id,
                        LeaveTypeId = p.LeaveTypeId,
                        PriorityOrder = p.Order
                    }).ToList();

                    _db.LateComingPolicyLeavePriorities.AddRange(leaveEntities);
                }

                await _db.SaveChangesAsync();
                await _graceService.UpdateGrace(model);
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Policy saved successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] = ex.Message;
                ViewBag.Companies = await _dps.GetCompanySelectList();

                var leaves = await _dps.GetLookupSelectListId("LKP0012");

                if (model.LeavePriorities != null && model.LeavePriorities.Any())
                {
                    // reorder leaves based on saved priority
                    leaves = leaves
                        .OrderBy(l =>
                        {
                            var match = model.LeavePriorities
                                .FirstOrDefault(p => p.LeaveTypeId == int.Parse(l.Value));
                            return match?.PriorityOrder ?? int.MaxValue;
                        })
                        .ToList();
                }

                ViewBag.Leaves = leaves;
                return View(model);
            }
        }

        #region API Calls
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id, bool isActive)
        {
            var data = await _db.GracePeriods.FindAsync(id);
            if (data == null)
                return Json(new { success = false });

            data.IsActive = isActive;
            await _db.SaveChangesAsync();

            return Json(new { success = true });
        }


        #endregion
    }
}