using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers.Recruitment
{
    public class JobVacancyRequestController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly NumberSeriesCodeGeneratorService _numberSeriesService;
        private readonly IDropdownService _dropdownService;

        public JobVacancyRequestController(
            HRMSDbContext context,
            NumberSeriesCodeGeneratorService numberSeriesService,
            IDropdownService dropdownService)
        {
            _context = context;
            _numberSeriesService = numberSeriesService;
            _dropdownService = dropdownService;
        }

        // ===============================
        // INDEX
        // ===============================
        public async Task<IActionResult> Index()
        {
            var list = await (
                from j in _context.JobVacancyRequests

                join c in _context.CompanyMasters
                    on j.CompanyId equals c.CompanyId into comp
                from c in comp.DefaultIfEmpty()

                join l in _context.LocationMasters
                    on j.LocationID equals l.LocationId into loc
                from l in loc.DefaultIfEmpty()

                join d in _context.DepartmentMasters
                    on j.DepartmentId equals d.DepartmentId into dept
                from d in dept.DefaultIfEmpty()

                join des in _context.DesignationMasters
                    on j.DesignationId equals des.DesigId into desg
                from des in desg.DefaultIfEmpty()

                join rp in _context.RecruitmentPlans
                    on j.RecruitmentPlanId equals rp.Id into plan
                from rp in plan.DefaultIfEmpty()

                select new JobVacancyRequest
                {
                    Id = j.Id,
                    JobCode = j.JobCode,
                    JobTitle = j.JobTitle,

                    CompanyName = c.CompanyName,
                    LocationName = l.LocationName,
                    Department = d.DepartmentName,
                    Designation = des.DesignationName,
                    Level = des.Level,
                    RecruitmentPlanNumber = rp.RecruitmentPlanNumber,
                    QuotaAvailable = rp.QuotaAvailable,
                    RecruitmentPlanId = j.RecruitmentPlanId,
                    Country = j.Country,
                    NoOfVacancies = j.NoOfVacancies,
                    ApplicationDeadline = j.ApplicationDeadline
                }
            ).OrderByDescending(x => x.Id).ToListAsync();

            return View(list);
        }

        public async Task<IActionResult> Create(int? id)
        {
            JobVacancyRequest model = new JobVacancyRequest();

            if (id != null)
            {
                model = await _context.JobVacancyRequests.FindAsync(id);
                if (model == null)
                    return NotFound();
            }
            else
            {
                model.JobCode = "Auto Generated";
            }

            await LoadDropdowns(model);
            return View(model);
        }

        // ===============================
        // CREATE (POST)
        // ===============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(JobVacancyRequest model)
        {
            if (model == null)
                return BadRequest();

            ModelState.Remove("JobCode");

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(model);
                return View(model);
            }

            // ================= MULTI-SELECT =================

            model.SalaryAndBenefits = model.Benefits != null && model.Benefits.Any()
                ? string.Join(",", model.Benefits)
                : "";

            model.JobSummary = model.SkillIds != null && model.SkillIds.Any()
                ? string.Join(",", model.SkillIds)
                : "";

            // ================= COMPANY =================

            if (model.CompanyId.HasValue)
            {
                model.CompanyName = await _context.CompanyMasters
                    .Where(x => x.CompanyId == model.CompanyId)
                    .Select(x => x.CompanyName)
                    .FirstOrDefaultAsync();
            }

            // ================= LOCATION =================

            if (model.LocationID.HasValue)
            {
                model.LocationName = await _context.LocationMasters
                    .Where(x => x.LocationId == model.LocationID)
                    .Select(x => x.LocationName)
                    .FirstOrDefaultAsync();
            }

            // ================= DEPARTMENT =================

            if (model.DepartmentId.HasValue)
            {
                model.Department = await _context.DepartmentMasters
                    .Where(x => x.DepartmentId == model.DepartmentId)
                    .Select(x => x.DepartmentName)
                    .FirstOrDefaultAsync();
            }

            // ================= DESIGNATION =================

            if (model.DesignationId.HasValue)
            {
                model.Designation = await _context.DesignationMasters
                    .Where(x => x.DesigId == model.DesignationId)
                    .Select(x => x.DesignationName)
                    .FirstOrDefaultAsync();
            }

            // ================= COUNTRY =================

            if (model.CountryId.HasValue)
            {
                model.Country = await _context.Countries
                    .Where(x => x.Id == model.CountryId)
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync();
            }

            // ================= RECRUITMENT PLAN =================

            if (model.RecruitmentPlanId.HasValue)
            {
                model.RecruitmentPlanNumber = await _context.RecruitmentPlans
                    .Where(x => x.Id == model.RecruitmentPlanId)
                    .Select(x => x.RecruitmentPlanNumber)
                    .FirstOrDefaultAsync();
            }

            // ================= INSERT =================

            if (model.Id == 0)
            {
                if (!model.CompanyId.HasValue || !model.LocationID.HasValue)
                {
                    ModelState.AddModelError("", "Company and Location are required.");
                    await LoadDropdowns(model);
                    return View(model);
                }

                // ================= GENERATE JOB CODE =================

                var result = await _numberSeriesService.GetNextCodeReadOnlyAsync(
                    model.CompanyId.Value,
                    model.LocationID.Value,
                    "JobCode",
                    DateTime.Now);

                if (!result.Success)
                {
                    ModelState.AddModelError("", result.Error);

                    await LoadDropdowns(model);
                    return View(model);
                }

                // ================= SET GENERATED CODE =================

                model.JobCode = result.Code;

                model.CreatedDate = DateTime.Now;

                // ================= SAVE =================

                await _context.JobVacancyRequests.AddAsync(model);

                await _context.SaveChangesAsync();

                // ================= UPDATE NEXT SEQUENCE =================

                await _numberSeriesService.UpdateNumberSeriesSequenceAsync(
                    result.NumberSeriesId,
                    model.JobCode);
            }

            // ================= UPDATE =================

            else
            {
                var existing = await _context.JobVacancyRequests
                    .FirstOrDefaultAsync(x => x.Id == model.Id);

                if (existing == null)
                    return NotFound();

                existing.JobTitle = model.JobTitle;

                existing.CompanyId = model.CompanyId;
                existing.CompanyName = model.CompanyName;

                existing.LocationID = model.LocationID;
                existing.LocationName = model.LocationName;

                existing.DepartmentId = model.DepartmentId;
                existing.Department = model.Department;

                existing.DesignationId = model.DesignationId;
                existing.Designation = model.Designation;

                existing.CountryId = model.CountryId;
                existing.Country = model.Country;

                existing.NoOfVacancies = model.NoOfVacancies;

                existing.GenderRequirement = model.GenderRequirement;

                existing.RoundOfInterview = model.RoundOfInterview;

                existing.SalaryAndBenefits = model.SalaryAndBenefits;

                existing.ApplicationDeadline = model.ApplicationDeadline;

                existing.JobSummary = model.JobSummary;

                existing.RecruitmentPlanId = model.RecruitmentPlanId;
                existing.RecruitmentPlanNumber = model.RecruitmentPlanNumber;

                existing.QuotaAvailable = model.QuotaAvailable;

                existing.Benefits = model.Benefits;

                existing.BudgetApproved = model.BudgetApproved;

                existing.CTCMax = model.CTCMax;
                existing.CTCMin = model.CTCMin;

                existing.Level = model.Level;

                existing.Proficiency = model.Proficiency;

                existing.ReplacementEmployeeId = model.ReplacementEmployeeId;

                existing.JobLocationType = model.JobLocationType;

                existing.ReplacementOrNew = model.ReplacementOrNew;
                existing.Experience = model.Experience;

                existing.RelevantExperience = model.RelevantExperience;
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Saved Successfully!";

            return RedirectToAction("Index");
        }

        public IActionResult Search(string jobCode, int plan)
        {
            ViewBag.JobCode = jobCode;
            ViewBag.Plan = plan;

            // ================= JOB TITLE =================

            var job = _context.JobVacancyRequests
                .FirstOrDefault(x =>
                    x.JobCode == jobCode &&
                    x.RecruitmentPlanId == plan);

            ViewBag.JobTitle = job?.JobTitle ?? "";

            // ================= RESUMES =================

            var resumes = _context.ResumeBanks.ToList();

            // 🔥 GLOBAL SHORTLIST CHECK

            var shortlistedIds = _context.CandidateShortlists
                .Where(x => x.Status == 1)
                .Select(x => x.ResumeId)
                .Where(x => x.HasValue)
                .Select(x => x.Value)
                .Distinct()
                .ToList();

            ViewBag.Shortlisted = shortlistedIds;

            // 🔥 STORE JOBWISE SHORTLIST DATA

            //var shortlistMap = _context.CandidateShortlists
            //    .Where(x => x.Status == 1)
            //    .Select(x => new
            //    {
            //        x.ResumeId,
            //        x.JobCode
            //    })
            //    .ToList();
            var shortlistMap = (
    from cs in _context.CandidateShortlists

    join j in _context.JobVacancyRequests
        on cs.JobCode equals j.JobCode

    where cs.Status == 1

    select new
    {
        cs.ResumeId,
        j.JobTitle
    })

    .Distinct()

    .ToList();

            ViewBag.ShortlistMap = shortlistMap;

            return View(resumes);
        }


        // public IActionResult Search(string jobCode, int plan)
        // {
        //     ViewBag.JobCode = jobCode;
        //     ViewBag.Plan = plan;

        //     var jobTitle = _context.JobVacancyRequests
        //.Where(x => x.JobCode == jobCode)
        //.Select(x => x.JobTitle)
        //.FirstOrDefault();

        //     ViewBag.JobTitle = jobTitle;

        //     var resumes = _context.ResumeBanks.ToList();

        //     // ✅ ONLY PLAN + STATUS (STABLE FIX)
        //     var shortlistedIds = _context.CandidateShortlists
        //         .Where(x => x.Status == 1
        //             && x.RecruitmentPlanId == plan)
        //         .Select(x => x.ResumeId)
        //         .Where(x => x.HasValue)
        //         .Select(x => x.Value)
        //         .Distinct()
        //         .ToList();

        //     ViewBag.Shortlisted = shortlistedIds;

        //     return View(resumes);
        // }


        private async Task LoadDropdowns(JobVacancyRequest model = null)
        {
            ViewBag.CompanyList = new SelectList(
                await _context.CompanyMasters.ToListAsync(),
                "CompanyId",
                "CompanyName",
                model?.CompanyId);

            ViewBag.LocationList = new SelectList(
                await _context.LocationMasters.ToListAsync(),
                "LocationId",
                "LocationName",
                model?.LocationID);

            ViewBag.DepartmentList = new SelectList(
                await _context.DepartmentMasters.ToListAsync(),
                "DepartmentId",
                "DepartmentName",
                model?.DepartmentId);

            ViewBag.DesignationList = new SelectList(
    (await _context.DesignationMasters
        .GroupBy(d => d.DesignationName)
        .Select(g => g.First())
        .ToListAsync()),
    "DesigId",
    "DesignationName",
    model?.DesignationId
);
            

            ViewBag.RecruitmentPlanList = new SelectList(
                await _context.RecruitmentPlans
                    .Select(x => new
                    {
                        x.Id,
                        x.RecruitmentPlanNumber
                    }).ToListAsync(),
                "Id",
                "RecruitmentPlanNumber",
                model?.RecruitmentPlanId);

            ViewBag.SkillList = new SelectList(
                await _context.SkillMasters.ToListAsync(),
                "Id",
                "Name");

            ViewBag.EmployeeList = new SelectList(
                await _context.Employees.ToListAsync(),
                "Id",
                "FirstName");

            ViewBag.GenderRequirement =
                await _dropdownService.GetLookupSelectList("LKP0002");

            ViewBag.LevelList = await _context.DesignationMasters
                .Where(x => x.IsActive)
                .Select(x => x.Level)
                .Distinct()
                .OrderBy(x => x)
                .Select(x => new SelectListItem
                {
                    Value = x.ToString(),
                    Text = x.ToString()
                }).ToListAsync();
            ViewBag.CountryList = new SelectList(
    await _context.Countries.ToListAsync(),
    "Id",
    "Name",
    model?.CountryId);
        }

        
        [HttpGet]
        public async Task<JsonResult> GetPlanByFilters(
    int companyId,
    int locationId,
    string level,
    int? departmentId)
        {
            int levelInt = 0;

            int.TryParse(level, out levelInt);

            var query = _context.RecruitmentPlans
                .Where(x =>
                    x.Company == companyId &&
                    x.LocationId == locationId &&
                    x.DepartmentId == departmentId);

            // 🔥 LEVEL OPTIONAL
            if (!string.IsNullOrEmpty(level))
            {
                query = query.Where(x => x.Level == levelInt);
            }

            var plans = await query
                .Select(x => new
                {
                    id = x.Id,
                    quota = x.Balance,
                    planNumber = x.RecruitmentPlanNumber
                })
                .ToListAsync();

            return Json(plans);
        }
















        //[HttpGet]
        //public async Task<JsonResult> GetPlanByFilters(int companyId, int locationId, string level, int? departmentId)
        //{
        //    // Convert level safely
        //    int levelInt = 0;
        //    int.TryParse(level, out levelInt);

        //    var plan = await _context.RecruitmentPlans
        //        .Where(x =>
        //            x.Company == companyId &&            // your column name
        //            x.LocationId == locationId &&
        //            x.Level == levelInt &&
        //            x.DepartmentId == departmentId)
        //        .Select(x => new
        //        {
        //            id = x.Id,
        //            quota = x.Balance,
        //            //vacancies = x.NoOfVacany
        //        })
        //        .FirstOrDefaultAsync();

        //    return Json(plan);
        //}


        // ===============================
        // DROPDOWN AJAX
        // ===============================
        [HttpGet]
        public async Task<JsonResult> GetDropdownData(int companyId, int? locationId)
        {
            var locations = await _context.LocationMasters
                .Where(x => x.Ref_CompanyId == companyId)
                .Select(x => new
                {
                    id = x.LocationId,
                    name = x.LocationName
                }).ToListAsync();

            var departments = new List<object>();
            var designations = new List<object>();

            if (locationId.HasValue)
            {
                departments = await _context.DepartmentMasters
                    .Where(x => x.Ref_CompanyId == companyId
                             && x.Ref_LocationId == locationId)
                    .Select(x => new
                    {
                        id = x.DepartmentId,
                        name = x.DepartmentName
                    }).ToListAsync<object>();

                designations = await _context.DesignationMasters
                    .Where(x => x.Ref_CompanyId == companyId
                             && x.Ref_LocationId == locationId)
                    .Select(x => new
                    {
                        id = x.DesigId,
                        name = x.DesignationName
                    }).ToListAsync<object>();
            }

            return Json(new { locations, departments, designations });
        }



        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var data = await _context.JobVacancyRequests
                .FirstOrDefaultAsync(x => x.Id == id);

            if (data == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Record not found."
                });
            }

            _context.JobVacancyRequests.Remove(data);

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Deleted Successfully!"
            });
        }
    }
}


