using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class ResumeBankController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly IWebHostEnvironment _env;
    private readonly NumberSeriesCodeGeneratorService _numberSeriesService;

    public ResumeBankController(
        HRMSDbContext context,
        IWebHostEnvironment env,
        NumberSeriesCodeGeneratorService numberSeriesService)
    {
        _context = context;
        _env = env;
        _numberSeriesService = numberSeriesService;
    }

    // ================= INDEX =================
    public async Task<IActionResult> Index(string search, string skill)
    {
        var data = _context.ResumeBanks.AsQueryable();

        if (!string.IsNullOrEmpty(search))
            data = data.Where(x => x.CandidateName.Contains(search));

        if (!string.IsNullOrEmpty(skill))
            data = data.Where(x => x.Skills.Contains(skill));

        var list = await data
            .OrderByDescending(x => x.CreatedDate)
            .ToListAsync();

        ViewBag.CompanyList = await _context.CompanyMasters
            .ToDictionaryAsync(x => x.CompanyId, x => x.CompanyName);

        ViewBag.LocationList = await _context.LocationMasters
            .ToDictionaryAsync(x => x.LocationId, x => x.LocationName);

        return View(list);
    }

    // ================= CREATE GET =================
    public IActionResult Create()
    {
        LoadDropdowns();
        return View(new ResumeBank());
    }


    // ================= EDIT =================

    public async Task<IActionResult> Edit(int id)
    {
        var data = await _context.ResumeBanks.FindAsync(id);

        if (data == null)
            return NotFound();

        LoadDropdowns(data.CompanyId, data.LocationId);

        var skillList = new List<SkillVM>();

        if (!string.IsNullOrEmpty(data.Skills))
        {
            var skills = data.Skills.Split(",");

            foreach (var s in skills)
            {
                var item = s.Trim();

                // Example:
                // java (4 yrs - Intermediate)
                // 1 (3 yrs - Expert)

                string skillName = "";
                decimal experience = 0;
                string level = "";

                // ================= SKILL NAME =================

                if (item.Contains("("))
                {
                    skillName = item.Split('(')[0].Trim();
                }
                else
                {
                    skillName = item;
                }

                // ================= IF SKILL IS ID =================

                if (int.TryParse(skillName, out int skillId))
                {
                    var dbSkillName = await _context.SkillMasters
                        .Where(x => x.Id == skillId)
                        .Select(x => x.Name)
                        .FirstOrDefaultAsync();

                    if (!string.IsNullOrEmpty(dbSkillName))
                    {
                        skillName = dbSkillName;
                    }
                }

                // ================= INNER TEXT =================

                if (item.Contains("(") && item.Contains(")"))
                {
                    var innerText = item.Substring(
                        item.IndexOf("(") + 1,
                        item.IndexOf(")") - item.IndexOf("(") - 1
                    );

                    // Example:
                    // 4 yrs - Intermediate

                    if (innerText.Contains("-"))
                    {
                        var arr = innerText.Split('-');

                        // EXPERIENCE
                        var expText = arr[0]
                            .Replace("yrs", "")
                            .Replace("yr", "")
                            .Trim();

                        decimal.TryParse(expText, out experience);

                        // LEVEL
                        level = arr[1].Trim();
                    }
                }

                skillList.Add(new SkillVM
                {
                    SkillName = skillName,
                    Experience = experience,
                    Level = level
                });
            }
        }

        ViewBag.SkillData = skillList;

        return View("Create", data);
    }

    //public async Task<IActionResult> Edit(int id)
    //{
    //    var data = await _context.ResumeBanks.FindAsync(id);

    //    if (data == null)
    //        return NotFound();

    //    LoadDropdowns(data.CompanyId, data.LocationId);

    //    var skillList = new List<SkillVM>();

    //    if (!string.IsNullOrEmpty(data.Skills))
    //    {
    //        var skills = data.Skills.Split(",");

    //        foreach (var s in skills)
    //        {
    //            // Example:
    //            // 1 (3 yrs - Expert)

    //            var item = s.Trim();

    //            // GET ID
    //            var skillIdText = item.Split('(')[0].Trim();

    //            int skillId = Convert.ToInt32(skillIdText);

    //            // GET NAME
    //            var skillName = _context.SkillMasters
    //                                    .Where(x => x.Id == skillId)
    //                                    .Select(x => x.Name)
    //                                    .FirstOrDefault();

    //            // GET INNER TEXT
    //            var innerText = "";

    //            if (item.Contains("(") && item.Contains(")"))
    //            {
    //                innerText = item.Substring(
    //                    item.IndexOf("(") + 1,
    //                    item.IndexOf(")") - item.IndexOf("(") - 1
    //                );
    //            }

    //            // innerText = "3 yrs - Expert"

    //            decimal experience = 0;

    //            string level = "";

    //            if (innerText.Contains("-"))
    //            {
    //                var arr = innerText.Split('-');

    //                // EXPERIENCE
    //                var expText = arr[0]
    //                    .Replace("yrs", "")
    //                    .Replace("yr", "")
    //                    .Trim();

    //                decimal.TryParse(expText, out experience);

    //                // PROFICIENCY
    //                level = arr[1].Trim();
    //            }

    //            skillList.Add(new SkillVM
    //            {
    //                SkillName = skillName,
    //                Experience = experience,
    //                Level = level
    //            });
    //        }
    //    }

    //    ViewBag.SkillData = skillList;

    //    return View("Create", data);
    //}



    [HttpPost]
    public async Task<IActionResult> Create(
     ResumeBank model,
     IFormFile resumeFile,
     List<string> SkillNames,
     List<string> SkillLevel,
     List<decimal> SkillExperience)
    {
        // ================= VALIDATION =================

        if (model.CompanyId == null || model.LocationId == null)
        {
            ModelState.AddModelError("", "Company and Location are required");
        }
        if (model.Id > 0)
        {
            ModelState.Remove("resumeFile");
            ModelState.Remove("ResumePath");
        }

        // DEBUG

        foreach (var modelError in ModelState)
        {
            var key = modelError.Key;

            foreach (var error in modelError.Value.Errors)
            {
                Console.WriteLine($"KEY: {key}");
                Console.WriteLine($"ERROR: {error.ErrorMessage}");
            }
        }

        if (!ModelState.IsValid)
        {
            LoadDropdowns(model.CompanyId, model.LocationId);

            return View(model);
        }

        // ================= SKILLS =================

        if (SkillNames != null && SkillNames.Any())
        {
            var skillList = new List<string>();

            for (int i = 0; i < SkillNames.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(SkillNames[i]))
                {
                    var exp = SkillExperience.Count > i
                        ? SkillExperience[i]
                        : 0;

                    var level = SkillLevel.Count > i
                        ? SkillLevel[i]
                        : "";

                    skillList.Add(
                        $"{SkillNames[i]} ({exp} yrs - {level})");
                }
            }

            model.Skills = string.Join(", ", skillList);
        }

        // ================= FILE UPLOAD =================

        if (resumeFile != null && resumeFile.Length > 0)
        {
            string folder = Path.Combine(
                _env.WebRootPath,
                "resumes");

            Directory.CreateDirectory(folder);

            string fileName =
                Guid.NewGuid() +
                Path.GetExtension(resumeFile.FileName);

            string path = Path.Combine(folder, fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await resumeFile.CopyToAsync(stream);
            }

            model.ResumePath = "/resumes/" + fileName;
        }

        // ================= INSERT =================

        if (model.Id == 0)
        {
            model.CreatedDate = DateTime.Now;

            // ===== GENERATE NUMBER =====

            var result = await _numberSeriesService
                .GetNextCodeReadOnlyAsync(
                    model.CompanyId.Value,
                    model.LocationId.Value,
                    "ResumeBank",
                    DateTime.Now);

            // ===== CHECK RESULT =====

            if (!result.Item1)
            {
                ModelState.AddModelError("", result.Item4);

                LoadDropdowns(
                    model.CompanyId,
                    model.LocationId);

                return View(model);
            }

            // ===== ASSIGN GENERATED CODE =====

            model.Seq_No = result.Item2;

            // ===== SAVE DATA =====

            await _context.ResumeBanks.AddAsync(model);

            await _context.SaveChangesAsync();

            // ===== UPDATE NUMBER SERIES =====

            await _numberSeriesService
                .UpdateNumberSeriesSequenceAsync(
                    result.Item3,
                    result.Item2);
        }

        // ================= UPDATE =================

        else
        {
            var existing = await _context.ResumeBanks
                .FindAsync(model.Id);

            if (existing == null)
                return NotFound();

            // ===== UPDATE BASIC FIELDS =====

            existing.CompanyId = model.CompanyId;

            existing.LocationId = model.LocationId;

            existing.CandidateName = model.CandidateName;

            existing.Gender = model.Gender;

            existing.TotalExperience = model.TotalExperience;

            existing.RelevantExperience = model.RelevantExperience;

            existing.Skills = model.Skills;

            existing.CurrentCTC = model.CurrentCTC;

            existing.ExpectedCTC = model.ExpectedCTC;

            existing.Proficiency = model.Proficiency;

            // ===== UPDATE RESUME ONLY IF NEW FILE UPLOADED =====

            if (resumeFile != null && resumeFile.Length > 0)
            {
                string folder = Path.Combine(
                    _env.WebRootPath,
                    "resumes");

                Directory.CreateDirectory(folder);

                string fileName =
                    Guid.NewGuid() +
                    Path.GetExtension(resumeFile.FileName);

                string path = Path.Combine(folder, fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await resumeFile.CopyToAsync(stream);
                }

                existing.ResumePath = "/resumes/" + fileName;
            }

            // ===== SAVE =====

            _context.ResumeBanks.Update(existing);

            await _context.SaveChangesAsync();
        }
        //else
        //{
        //    var existing = await _context.ResumeBanks
        //        .FindAsync(model.Id);

        //    if (existing == null)
        //        return NotFound();

        //    existing.CompanyId = model.CompanyId;

        //    existing.LocationId = model.LocationId;

        //    existing.CandidateName = model.CandidateName;

        //    existing.Gender = model.Gender;

        //    existing.TotalExperience = model.TotalExperience;

        //    existing.RelevantExperience = model.RelevantExperience;

        //    existing.Skills = model.Skills;

        //    existing.CurrentCTC = model.CurrentCTC;

        //    existing.ExpectedCTC = model.ExpectedCTC;

        //    existing.Proficiency = model.Proficiency;

        //    if (!string.IsNullOrEmpty(model.ResumePath))
        //    {
        //        existing.ResumePath = model.ResumePath;
        //    }

        //    await _context.SaveChangesAsync();
        //}

        return RedirectToAction("Index");
    }

    
    public async Task<IActionResult> Delete(int id)
    {
        var data = await _context.ResumeBanks.FindAsync(id);
        if (data != null)
        {
            _context.ResumeBanks.Remove(data);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Index");
    }

    // ================= DROPDOWN HELPER =================
    private void LoadDropdowns(int? companyId = null, int? locationId = null)
    {
        ViewBag.CompanyList = new SelectList(
            _context.CompanyMasters,
            "CompanyId",
            "CompanyName",
            companyId);

        ViewBag.LocationList = new SelectList(
            _context.LocationMasters,
            "LocationId",
            "LocationName",
            locationId);

        ViewBag.SkillList = _context.SkillMasters
        .Select(s => new SelectListItem
        {
            Value = s.Id.ToString(),
            Text = s.Name
        }).ToList();
    }

    // ================= AJAX =================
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

        var departments = await _context.DepartmentMasters
            .Where(x => x.Ref_CompanyId == companyId
                     && x.Ref_LocationId == locationId)
            .Select(x => new
            {
                id = x.DepartmentId,
                name = x.DepartmentName
            }).ToListAsync<object>();

        return Json(new { locations, departments });
    }

    //// ================= SHORTLIST =================
    public IActionResult Shortlist(int id, string jobCode, int plan)
    {
        var resume = _context.ResumeBanks.FirstOrDefault(x => x.Id == id);

        if (resume == null)
            return NotFound();

        var exists = _context.CandidateShortlists
            .Any(x => x.ResumeId == id
                   && x.JobCode == jobCode
                   && x.RecruitmentPlanId == plan);

        if (!exists)
        {
            var data = new CandidateShortlist
            {
                ResumeId = id, // ✅ correct mapping
                JobCode = jobCode,
                RecruitmentPlanId = plan,
                CandidateName = resume.CandidateName,
                Experience = resume.TotalExperience,
                ShortlistedOn = DateTime.Now,
                Status = 1
            };

            _context.CandidateShortlists.Add(data);
            _context.SaveChanges();
        }

        return RedirectToAction("Search", "JobVacancyRequest", new
        {
            jobCode = jobCode,
            plan = plan
        });
    }



    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    //public IActionResult Shortlist(int id, string jobCode, int plan)
    //{
    //    var resume = _context.ResumeBanks.FirstOrDefault(x => x.Id == id);
    //    if (resume == null) return NotFound();

    //    var exists = _context.CandidateShortlists
    //        .Any(x => x.ResumeId == id
    //               && x.JobCode == jobCode
    //               && x.RecruitmentPlanId == plan);

    //    if (!exists)
    //    {
    //        var data = new CandidateShortlist
    //        {
    //            ResumeId = id,
    //            JobCode = jobCode,
    //            RecruitmentPlanId = plan,
    //            CandidateName = resume.CandidateName,
    //            Experience = resume.TotalExperience,
    //            ShortlistedOn = DateTime.Now,
    //            Status = 1
    //        };

    //        _context.CandidateShortlists.Add(data);
    //        _context.SaveChanges();
    //    }

    //    return RedirectToAction("Search", "JobVacancyRequest", new
    //    {
    //        jobCode = jobCode,
    //        plan = plan
    //    });



    //}

    public IActionResult Download(string path)
    {
        // 1. Validate input
        if (string.IsNullOrEmpty(path))
            return NotFound("Invalid file path");

        // 2. Remove starting slash if present
        path = path.TrimStart('/');

        path = path.Replace("/", Path.DirectorySeparatorChar.ToString());
        // 3. Prevent path traversal (important security fix)
        if (path.Contains(".."))
            return BadRequest("Invalid path");

        // 4. Build full physical path
        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", path);

        // 5. Check file exists
        if (!System.IO.File.Exists(filePath))
            return Content("File not found at: " + filePath); // helpful for debugging

        // 6. Get file name
        var fileName = Path.GetFileName(filePath);

        // 7. Return file (best way)
        return PhysicalFile(filePath, "application/octet-stream", fileName);
    }
}


















