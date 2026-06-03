using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class RecruitmentPlanController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly NumberSeriesCodeGeneratorService _numberSeriesService;

        public RecruitmentPlanController(
            HRMSDbContext context,
            NumberSeriesCodeGeneratorService numberSeriesService)
        {
            _context = context;
            _numberSeriesService = numberSeriesService;
        }

        // ================= INDEX =================
        public async Task<IActionResult> Index()
        {
            var data = await _context.RecruitmentPlans
                .OrderByDescending(x => x.Id)
                .ToListAsync();

            ViewBag.CompanyNames = await _context.CompanyMasters
                .ToDictionaryAsync(x => x.CompanyId, x => x.CompanyName);

            ViewBag.CountryNames = await _context.Countries
                .ToDictionaryAsync(x => x.Id, x => x.Name);

            ViewBag.DepartmentNames = await _context.DepartmentMasters
    .ToDictionaryAsync(x => x.DepartmentId, x => x.DepartmentName);

            ViewBag.LocationNames = await _context.LocationMasters
                .ToDictionaryAsync(x => x.LocationId, x => x.LocationName);

            return View(data);
        }

        // ================= CREATE GET =================
        public async Task<IActionResult> Create()
        {
            LoadDropdowns();

            var model = new RecruitmentPlan();

            var india = await _context.Countries
                .FirstOrDefaultAsync(x => x.Name == "India");

            if (india != null)
            {
                model.SourceCountry = india.Id;
            }

            // Number will be generated in POST
            model.RecruitmentPlanNumber = "AUTO-GEN";

            return View(model);
        }

        // ================= CREATE POST =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RecruitmentPlan model, IFormCollection form)
        {
            ModelState.Remove(nameof(model.RecruitmentPlanNumber));

            if (!ModelState.IsValid)
            {
                LoadDropdowns();
                return View(model);
            }

            if (model.Company == null || model.Company == 0)
            {
                TempData["ErrorRec"] = "Please select Company!";
                LoadDropdowns();
                return View(model);
            }

            if (model.LocationId == null || model.LocationId == 0)
            {
                TempData["ErrorRec"] = "Please select Location!";
                LoadDropdowns();
                return View(model);
            }

            int companyId = model.Company.Value;
            int locationId = model.LocationId.Value;

            // ================= STEP 0: COLLECT DEPARTMENTS =================
            var deptIds = new List<int>();

            int checkIndex = 0;
            while (form[$"Details[{checkIndex}].DepartmentId"].Count > 0)
            {
                if (!string.IsNullOrEmpty(form[$"Details[{checkIndex}].DepartmentId"]))
                {
                    deptIds.Add(Convert.ToInt32(form[$"Details[{checkIndex}].DepartmentId"]));
                }
                checkIndex++;
            }

            // ================= STEP 0.1: VALIDATION (IMPORTANT) =================
            var existingPlans = await _context.RecruitmentPlans
                .Where(x =>
                    x.Company == model.Company &&
                    x.LocationId == model.LocationId &&
                    deptIds.Contains(x.DepartmentId.Value) &&
                    x.Balance > 0)
                .ToListAsync();

            if (existingPlans.Any())
            {
                var deptNames = existingPlans
                    .Select(x => x.DepartmentName)
                    .Distinct();

                TempData["ErrorRec"] = $"Cannot create plan. Pending vacancies exist for: {string.Join(", ", deptNames)}";

                LoadDropdowns();
                return View(model);
            }

            // ================= STEP 1: GENERATE CODE =================
            int fy = GetFinancialYear(DateTime.Now);
            DateTime fyDate = new DateTime(fy, 4, 1);

            var result = await _numberSeriesService.GetNextCodeReadOnlyAsync(
                companyId,
                locationId,
                "RecruitmentPlan",
                fyDate
            );

            if (!result.Success || string.IsNullOrEmpty(result.Code))
            {
                TempData["ErrorRec"] = "Number Series not configured!";
                LoadDropdowns();
                return View(model);
            }

            string planNumber = result.Code;
            int numberSeriesId = result.NumberSeriesId;

            int index = 0;

            // ================= STEP 2: LOOP & INSERT =================
            while (form[$"Details[{index}].DepartmentId"].Count > 0)
            {
                var item = new RecruitmentPlan
                {
                    RecruitmentPlanNumber = planNumber,
                    Company = model.Company,
                    SourceCountry = model.SourceCountry,
                    LocationId = model.LocationId,
                    FromDate = model.FromDate,
                    ToDate = model.ToDate,
                    CreatedDate = DateTime.Now
                };

                // ===== LOCATION NAME =====
                var loc = await _context.LocationMasters
                    .FirstOrDefaultAsync(x => x.LocationId == model.LocationId);

                item.LocationName = loc?.LocationName ?? "";

                // ===== DETAILS =====
                item.DepartmentId = string.IsNullOrEmpty(form[$"Details[{index}].DepartmentId"])
                    ? null
                    : Convert.ToInt32(form[$"Details[{index}].DepartmentId"]);

                item.Level = string.IsNullOrEmpty(form[$"Details[{index}].Level"])
                    ? null
                    : Convert.ToInt32(form[$"Details[{index}].Level"]);

                item.RecruitmentType = form[$"Details[{index}].RecruitmentType"];

                item.NoOfVacany = string.IsNullOrEmpty(form[$"Details[{index}].NoOfVacany"])
                    ? null
                    : Convert.ToInt32(form[$"Details[{index}].NoOfVacany"]);

                item.VacancyFulfilled = string.IsNullOrEmpty(form[$"Details[{index}].VacancyFulfilled"])
                    ? null
                    : Convert.ToInt32(form[$"Details[{index}].VacancyFulfilled"]);

                item.Balance = (item.NoOfVacany ?? 0) - (item.VacancyFulfilled ?? 0);

                // ===== DEPARTMENT NAME =====
                if (item.DepartmentId != null)
                {
                    var dept = await _context.DepartmentMasters
                        .FirstOrDefaultAsync(d => d.DepartmentId == item.DepartmentId);

                    item.DepartmentName = dept?.DepartmentName ?? "";
                }

                _context.RecruitmentPlans.Add(item);

                index++;
            }

            // ================= STEP 3: SAVE =================
            await _context.SaveChangesAsync();

            // ================= STEP 4: UPDATE NUMBER SERIES =================
            await _numberSeriesService.UpdateNumberSeriesSequenceAsync(
                numberSeriesId,
                planNumber
            );

            TempData["SuccessRec"] = "Saved Successfully!";
            return RedirectToAction(nameof(Index));
        }


        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(RecruitmentPlan model, IFormCollection form)
        //{
        //    ModelState.Remove(nameof(model.RecruitmentPlanNumber));

        //    if (!ModelState.IsValid)
        //    {
        //        LoadDropdowns();
        //        return View(model);
        //    }

        //    if (model.Company == null || model.Company == 0)
        //    {
        //        TempData["ErrorRec"] = "Please select Company!";
        //        LoadDropdowns();
        //        return View(model);
        //    }

        //     if (model.LocationId == null || model.LocationId == 0)
        //    {
        //        TempData["ErrorRec"] = "Please select Location!";
        //        LoadDropdowns();
        //        return View(model);
        //    }

        //    int companyId = model.Company.Value;
        //    int locationId = model.LocationId.Value;

        //    int fy = GetFinancialYear(DateTime.Now);
        //    DateTime fyDate = new DateTime(fy, 4, 1);

        //    // ================= STEP 1: GENERATE CODE =================
        //    var result = await _numberSeriesService.GetNextCodeReadOnlyAsync(
        //        companyId,
        //        locationId,
        //        "RecruitmentPlan",
        //        fyDate
        //    );

        //    if (!result.Success || string.IsNullOrEmpty(result.Code))
        //    {
        //        TempData["ErrorRec"] = "Number Series not configured!";
        //        LoadDropdowns();
        //        return View(model);
        //    }

        //    string planNumber = result.Code;
        //    int numberSeriesId = result.NumberSeriesId;

        //    int index = 0;

        //    // ================= STEP 2: LOOP MULTIPLE ROWS =================
        //    while (form[$"Details[{index}].DepartmentId"].Count > 0)
        //    {
        //        var item = new RecruitmentPlan
        //        {
        //            RecruitmentPlanNumber = planNumber,
        //            Company = model.Company,
        //            SourceCountry = model.SourceCountry,
        //            LocationId = model.LocationId,
        //            FromDate = model.FromDate,
        //            ToDate = model.ToDate,
        //            CreatedDate = DateTime.Now
        //        };

        //        // ===== LOCATION NAME =====
        //        var loc = await _context.LocationMasters
        //            .FirstOrDefaultAsync(x => x.LocationId == model.LocationId);

        //        item.LocationName = loc?.LocationName ?? "";

        //        // ===== DETAILS =====
        //        item.DepartmentId = string.IsNullOrEmpty(form[$"Details[{index}].DepartmentId"])
        //            ? null
        //            : Convert.ToInt32(form[$"Details[{index}].DepartmentId"]);

        //        item.Level = string.IsNullOrEmpty(form[$"Details[{index}].Level"])
        //            ? null
        //            : Convert.ToInt32(form[$"Details[{index}].Level"]);

        //        item.RecruitmentType = form[$"Details[{index}].RecruitmentType"];

        //        item.NoOfVacany = string.IsNullOrEmpty(form[$"Details[{index}].NoOfVacany"])
        //            ? null
        //            : Convert.ToInt32(form[$"Details[{index}].NoOfVacany"]);

        //        item.VacancyFulfilled = string.IsNullOrEmpty(form[$"Details[{index}].VacancyFulfilled"])
        //            ? null
        //            : Convert.ToInt32(form[$"Details[{index}].VacancyFulfilled"]);

        //        item.Balance = (item.NoOfVacany ?? 0) - (item.VacancyFulfilled ?? 0);

        //        // ===== DEPARTMENT NAME =====
        //        if (item.DepartmentId != null)
        //        {
        //            var dept = await _context.DepartmentMasters
        //                .FirstOrDefaultAsync(d => d.DepartmentId == item.DepartmentId);

        //            item.DepartmentName = dept?.DepartmentName ?? "";
        //        }

        //        _context.RecruitmentPlans.Add(item);

        //        index++;
        //    }

        //    // ================= STEP 3: SAVE DATA =================
        //    await _context.SaveChangesAsync();

        //    // ================= STEP 4: UPDATE NUMBER SERIES =================
        //    await _numberSeriesService.UpdateNumberSeriesSequenceAsync(
        //        numberSeriesId,
        //        planNumber
        //    );

        //    TempData["SuccessRec"] = "Saved Successfully!";
        //    return RedirectToAction(nameof(Index));
        //}


        public async Task<IActionResult> Edit(int id)
        {
            var data = await _context.RecruitmentPlans.FindAsync(id);
            if (data == null) return NotFound();

            LoadDropdowns();
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, RecruitmentPlan model)
        {
            if (id != model.Id) return NotFound();

            if (!ModelState.IsValid)
            {
                LoadDropdowns();
                return View(model);
            }

            var existing = await _context.RecruitmentPlans.FindAsync(id);
            if (existing == null) return NotFound();

            existing.Company = model.Company;
            existing.SourceCountry = model.SourceCountry;
            existing.LocationId = model.LocationId;
            existing.Level = model.Level;
            existing.RecruitmentType = model.RecruitmentType;
            existing.NoOfVacany = model.NoOfVacany;
            existing.VacancyFulfilled = model.VacancyFulfilled;
            existing.Qualification = model.Qualification;
            existing.Balance = (model.NoOfVacany ?? 0) - (model.VacancyFulfilled ?? 0);

            await _context.SaveChangesAsync();

            TempData["SuccessRec"] = "Updated Successfully!";
            return RedirectToAction(nameof(Index));
        }

        // ================= DELETE =================
        public async Task<IActionResult> Delete(int id)
        {
            var data = await _context.RecruitmentPlans.FindAsync(id);

            if (data != null)
            {
                _context.RecruitmentPlans.Remove(data);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<JsonResult> GetDepartments(int companyId, int locationId)
        {
            var data = await _context.DepartmentMasters
                .Where(d => d.IsActive &&
                            d.Ref_CompanyId == companyId &&
                            d.Ref_LocationId == locationId)
                .Select(d => new
                {
                    d.DepartmentId,
                    d.DepartmentName
                })
                .ToListAsync();

            return Json(data);
        }
        // ================= DROPDOWNS =================
        private void LoadDropdowns(int? companyId = null, int? locationId = null)
        {
            ViewBag.CompanyList = new SelectList(_context.CompanyMasters, "CompanyId", "CompanyName");

            ViewBag.CountryList = new SelectList(_context.Countries, "Id", "Name");

            ViewBag.LocationList = new SelectList(_context.LocationMasters, "LocationId", "LocationName");

            
            ViewBag.LevelList = _context.DesignationMasters
                .Where(x => x.IsActive)
                .Select(x => x.Level)
                .Distinct()
                .OrderBy(x => x)
                .Select(x => new SelectListItem
                {
                    Value = x.ToString(),
                    Text = x.ToString()
                }).ToList();

             ViewBag.DepartmentList = new SelectList(_context.DepartmentMasters, "DepartmentId", "DepartmentName");

        }

        //private void LoadDropdowns()
        //{
        //    ViewBag.CompanyList = new SelectList(_context.CompanyMasters, "CompanyId", "CompanyName");
        //    ViewBag.CountryList = new SelectList(_context.Countries, "Id", "Name");
        //    ViewBag.DepartmentList = new SelectList(_context.DepartmentMasters, "DepartmentId", "DepartmentName");
        //    ViewBag.LocationList = new SelectList(_context.LocationMasters, "LocationId", "LocationName");

        //    ViewBag.LevelList = _context.DesignationMasters
        //        .Where(x => x.IsActive)
        //        .Select(x => x.Level)
        //        .Distinct()
        //        .OrderBy(x => x)
        //        .Select(x => new SelectListItem
        //        {
        //            Value = x.ToString(),
        //            Text = x.ToString()
        //        }).ToList();
        //}

        // ================= FINANCIAL YEAR =================
        private static int GetFinancialYear(DateTime date)
        {
            return date.Month >= 4 ? date.Year : date.Year - 1;
        }
    }
}






