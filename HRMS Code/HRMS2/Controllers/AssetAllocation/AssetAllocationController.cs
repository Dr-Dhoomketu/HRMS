using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers.AssetAllocation
{
    public class AssetAllocationController : Controller
    {
        private readonly HRMSDbContext _context;

        public AssetAllocationController(HRMSDbContext context)
        {
            _context = context;
        }

        //====================================================
        // INDEX
        //====================================================
        public async Task<IActionResult> Index()
        {
            var data = await _context.AssetAllocations
                .Include(x => x.Company)
                .Include(x => x.Location)
                .Include(x => x.Department)
                .Include(x => x.Designation)
                .Include(x => x.Employee)
                .Include(x => x.Asset)
                .OrderByDescending(x => x.AllottedOn)
                .ToListAsync();

            return View(data);
        }

        //====================================================
        // CREATE GET
        //====================================================
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View(new AssetAllocationVM());
        }

        //====================================================
        // CREATE / UPDATE POST
        //====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AssetAllocationVM vm)
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdowns();
                return View(vm);
            }

            int i = 0;

            foreach (var row in vm.Rows)
            {
                bool isReturnable = Request.Form[$"Rows[{i}].IsReturnable"].Contains("true");
                bool isReturned = Request.Form[$"Rows[{i}].IsReturned"].Contains("true");
                bool damaged = Request.Form[$"Rows[{i}].Damaged"].Contains("true");
                bool replace = Request.Form[$"Rows[{i}].Replace"].Contains("true");

                // ==================================
                // UPDATE EXISTING RECORD
                // ==================================
                if (row.AllocationId.HasValue && row.AllocationId > 0)
                {
                    var existing = await _context.AssetAllocations
                        .FirstOrDefaultAsync(x => x.AllocationId == row.AllocationId);

                    if (existing != null)
                    {
                        existing.Ref_CompanyId = vm.Ref_CompanyId;
                        existing.Ref_LocationId = vm.Ref_LocationId;
                        existing.Ref_DepartmentId = vm.Ref_DepartmentId;
                        existing.Ref_DesignationId = vm.Ref_DesignationId;
                        existing.EmployeeId = vm.EmployeeId;

                        existing.AssetId = row.AssetId;
                        existing.AllottedOn = row.AllottedOn;
                        existing.IsReturnable = isReturnable;
                        existing.IsReturned = isReturned;
                        existing.ReturnDate = row.ReturnDate;

                        existing.Damaged = damaged;
                        existing.Remarks = row.Remarks;
                        existing.Replace = replace;

                        // ==================================
                        // REPLACEMENT HISTORY LOGIC
                        // ==================================
                        if (replace)
                        {
                            // old record close
                            existing.IsReturned = true;
                            existing.Damaged = true;
                            existing.Replace = true;
                            existing.ReturnDate = DateTime.Now;

                            // new replacement row insert
                            var newAllocation = new HRMS2.Models.AssetAllocation
                            {
                                Ref_CompanyId = vm.Ref_CompanyId,
                                Ref_LocationId = vm.Ref_LocationId,
                                Ref_DepartmentId = vm.Ref_DepartmentId,
                                Ref_DesignationId = vm.Ref_DesignationId,
                                EmployeeId = vm.EmployeeId,

                                // new selected asset
                                AssetId = row.AssetId,

                                AllottedOn = DateTime.Now,

                                IsReturnable = true,
                                IsReturned = false,

                                Damaged = false,
                                Replace = false,

                                Remarks = "Replacement Asset Issued",

                                ParentAllocationId = existing.AllocationId,
                                CreatedDate = DateTime.Now
                            };

                            _context.AssetAllocations.Add(newAllocation);
                        }
                    }
                }

                // ==================================
                // NEW INSERT
                // ==================================
                else
                {
                    var entity = new HRMS2.Models.AssetAllocation
                    {
                        Ref_CompanyId = vm.Ref_CompanyId,
                        Ref_LocationId = vm.Ref_LocationId,
                        Ref_DepartmentId = vm.Ref_DepartmentId,
                        Ref_DesignationId = vm.Ref_DesignationId,
                        EmployeeId = vm.EmployeeId,

                        AssetId = row.AssetId,
                        AllottedOn = row.AllottedOn,

                        IsReturnable = isReturnable,
                        IsReturned = isReturned,
                        ReturnDate = row.ReturnDate,

                        Damaged = damaged,
                        Replace = replace,
                        Remarks = row.Remarks,

                        ParentAllocationId = row.ParentAllocationId,

                        CreatedDate = DateTime.Now
                    };

                    _context.AssetAllocations.Add(entity);
                }

                i++;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Asset allocation saved successfully!";
            return RedirectToAction(nameof(Index));
        }


        public async Task<IActionResult> Edit(int id)
        {
            var data = await _context.AssetAllocations
                .FirstOrDefaultAsync(x => x.AllocationId == id);

            if (data == null)
                return NotFound();

            var rows = await _context.AssetAllocations
                .Where(x => x.EmployeeId == data.EmployeeId)
                .ToListAsync();

            var vm = new AssetAllocationVM
            {
                Ref_CompanyId = data.Ref_CompanyId,
                Ref_LocationId = data.Ref_LocationId,
                Ref_DepartmentId = data.Ref_DepartmentId,
                Ref_DesignationId = data.Ref_DesignationId,
                EmployeeId = data.EmployeeId,

                Rows = rows.Select(x => new AssetAllocationRow
                {
                    AllocationId = x.AllocationId,
                    AssetId = x.AssetId,
                    AllottedOn = x.AllottedOn,
                    IsReturnable = x.IsReturnable,
                    IsReturned = x.IsReturned,
                    ReturnDate = x.ReturnDate
                }).ToList()
            };

            await LoadDropdowns();

            return View("Create", vm);
        }

        //====================================================
        // AJAX
        //====================================================
        public async Task<JsonResult> GetEmployeeAssets(int employeeId)
        {
            var data = await _context.AssetAllocations
                .Where(x => x.EmployeeId == employeeId)
                .Select(x => new
                {
                    assetId = x.AssetId,
                    allocationId = x.AllocationId,
                    assetName = x.Asset.AssetName,
                    allottedOn = x.AllottedOn.ToString("yyyy-MM-dd"),
                    isReturnable = x.IsReturnable,
                    isReturned = x.IsReturned,
                    returnDate = x.ReturnDate.HasValue
                        ? x.ReturnDate.Value.ToString("yyyy-MM-dd")
                        : ""
                })
                .ToListAsync();

            return Json(data);
        }

        //====================================================
        // DROPDOWNS
        //====================================================
        private async Task LoadDropdowns()
        {
            ViewBag.Company = await _context.CompanyMasters
                .Select(x => new SelectListItem
                {
                    Value = x.CompanyId.ToString(),
                    Text = x.CompanyName
                }).ToListAsync();

            ViewBag.Asset = await _context.Assets
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.AssetName
                }).ToListAsync();

            ViewBag.Location = await _context.LocationMasters
                .Select(x => new SelectListItem
                {
                    Value = x.LocationId.ToString(),
                    Text = x.LocationName
                }).ToListAsync();

            ViewBag.Department = await _context.DepartmentMasters
                .Select(x => new SelectListItem
                {
                    Value = x.DepartmentId.ToString(),
                    Text = x.DepartmentName
                }).ToListAsync();

            ViewBag.Designation = await _context.DesignationMasters
                .GroupBy(x => x.DesignationName)
                .Select(g => new SelectListItem
                {
                    Value = g.First().DesigId.ToString(),
                    Text = g.Key
                }).ToListAsync();

            ViewBag.Employee = await _context.Employees
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.FirstName + " " + x.LastName
                }).ToListAsync();
        }
    }
}






