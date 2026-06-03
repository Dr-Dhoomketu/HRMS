using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers.Recruitment
{
    public class CandidateInterviewTrackerController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly IDropdownService _dropdownService;

        public CandidateInterviewTrackerController(HRMSDbContext context,
            IDropdownService dropdownService)
        {
            _context = context;
            _dropdownService = dropdownService;
        }

        // =========================
        // LIST
        // =========================
        public async Task<IActionResult> Index()
        {
            var list = await _context.CandidateInterviewTrackers
                        .OrderByDescending(x => x.Id)
                        .ToListAsync();

            return View(list);
        }

        // =========================
        // CREATE / EDIT GET
        // =========================

        public async Task<IActionResult> Create(int? id)
        {
            await LoadJobs();
            await LoadCandidateShortlists();

            if (id == null)
                return View(new CandidateInterviewTracker());

            var data = await _context.CandidateInterviewTrackers.FindAsync(id);

            if (data == null)
                return NotFound();

            return View(data);
        }

        // =========================
        // CREATE / EDIT POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CandidateInterviewTracker model, IFormFile DocumentFile)
        {
            ModelState.Remove("DocumentFile");

            if (!ModelState.IsValid)
            {
                await LoadJobs();
                await LoadCandidateShortlists();
                return View(model);
            }

            // Job Details
            var job = await _context.JobVacancyRequests
                        .FirstOrDefaultAsync(x => x.Id == model.JobVacancyId);

            if (job != null)
            {
                model.JobCode = job.JobCode;
                model.JobName = job.JobTitle;
                model.RecruitmentPlanNumber = job.RecruitmentPlanNumber;
                model.QuotaAvailable = job.QuotaAvailable;
            }
            if(model.JobName != null)
            {
                var JobName = _context.JobVacancyRequests
                    .FirstOrDefault(x => x.Id == model.Id);

                model.JobName = JobName?.JobTitle;
            }
            // Candidate Details
            if (model.CandidateShortlistId != null)
            {
                var candidate = _context.CandidateShortlists
                    .FirstOrDefault(x => x.Id == model.CandidateShortlistId);

                model.CandidateName = candidate?.CandidateName;
            }

            // =========================
            // DOCUMENT LOGIC
            // =========================
            if (DocumentFile != null && DocumentFile.Length > 0)
            {
                var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                var fileName = Guid.NewGuid() + Path.GetExtension(DocumentFile.FileName);
                var filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await DocumentFile.CopyToAsync(stream);
                }

                model.DocumentPath = "/uploads/" + fileName;
            }
            else
            {
                // Hidden field OR DB fallback
                if (string.IsNullOrEmpty(model.DocumentPath) && model.CandidateShortlistId != null)
                {
                    var resume = (from cs in _context.CandidateShortlists
                                  join rb in _context.ResumeBanks
                                  on cs.ResumeId equals rb.Id
                                  where cs.Id == model.CandidateShortlistId
                                  select rb.ResumePath).FirstOrDefault();

                    model.DocumentPath = resume;
                }
            }

            // Safety
            if (string.IsNullOrEmpty(model.DocumentPath))
            {
                ModelState.AddModelError("", "Resume not found");
                await LoadJobs();
                await LoadCandidateShortlists();
                return View(model);
            }

            // Save
            if (model.Id == 0)
            {
                model.CreatedDate = DateTime.Now;
                await _context.CandidateInterviewTrackers.AddAsync(model);
            }
            else
            {
                _context.CandidateInterviewTrackers.Update(model);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // =========================
        // DELETE
        // =========================
        public IActionResult Delete(int id)
        {
            var data = _context.CandidateInterviewTrackers.Find(id);

            if (data != null)
            {
                _context.Remove(data);
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        // =========================
        // DROPDOWNS
        // =========================
        
        
        private async Task LoadJobs()
        {
            ViewBag.JobList = new SelectList(
                _context.JobVacancyRequests.Select(x => new
                {
                    x.Id,
                    x.JobTitle
                }),
                "Id",
                "JobTitle"

            );

            ViewBag.Nationality = await _dropdownService.GetNationalitySelectList();
        }

        private async Task LoadCandidateShortlists()
        {
            ViewBag.CandidateList = new SelectList(
                await _context.CandidateShortlists
                    .Where(x => x.Status == 1)
                    .Select(x => new
                    {
                        x.Id,
                        DisplayName = x.CandidateName + " (" + x.JobCode + ")"
                    }).ToListAsync(),
                "Id",
                "DisplayName"
            );
        }

        // =========================
        // AJAX APIs
        // =========================
        public JsonResult GetJobDetails(int jobId)
        {
            var job = _context.JobVacancyRequests
                .Where(x => x.Id == jobId)
                .Select(x => new
                {
                    jobCode = x.JobCode,
                    jobName = x.JobTitle,
                    planNumber = x.RecruitmentPlanNumber,
                    quota = x.QuotaAvailable,
                    jobType = x.JobLocationType
                }).FirstOrDefault();

            return Json(job);
        }

        public JsonResult GetCandidateResume(int shortlistId)
        {
            var data = (from cs in _context.CandidateShortlists
                        join rb in _context.ResumeBanks
                        on cs.ResumeId equals rb.Id
                        where cs.Id == shortlistId
                        select new
                        {
                            resumePath = rb.ResumePath
                        }).FirstOrDefault();

            return Json(data);
        }
    }
}














//using HRMS2.Data;
//using HRMS2.Models;
//using HRMS2.Services;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;

//namespace HRMS2.Controllers.Recruitment
//{
//    public class CandidateInterviewTrackerController : Controller
//    {
//        private readonly IDropdownService _dropdownService;
//        private readonly HRMSDbContext _context;

//        public CandidateInterviewTrackerController(HRMSDbContext context,
//    IDropdownService dropdownService)
//        {
//            _context = context;
//            _dropdownService = dropdownService;
//        }


//        // LIST
//        public async Task<IActionResult> Index()
//        {
//            var list = await _context.CandidateInterviewTrackers
//                        .OrderByDescending(x => x.Id)
//                        .ToListAsync();

//            return View(list);
//        }


//        // CREATE GET
//        public async Task<IActionResult> Create(int? id)
//        {
//            await LoadJobs();   // FIX
//            await LoadCandidateShortlists(); // ✅ ADD THIS

//            if (id == null)
//                return View(new CandidateInterviewTracker());

//            var data = await _context.CandidateInterviewTrackers.FindAsync(id);

//            if (data == null)
//                return NotFound();

//            return View(data);
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(CandidateInterviewTracker model, IFormFile DocumentFile)
//        {
//            ModelState.Remove("DocumentFile");

//            if (!ModelState.IsValid)
//            {
//                await LoadJobs();
//                await LoadCandidateShortlists();
//                return View(model);
//            }

//            // ✅ Get Job Details
//            var job = await _context.JobVacancyRequests
//                        .FirstOrDefaultAsync(x => x.Id == model.JobVacancyId);

//            if (job != null)
//            {
//                model.JobCode = job.JobCode;
//                model.JobName = job.JobTitle;
//                model.RecruitmentPlanNumber = job.RecruitmentPlanNumber;
//                model.QuotaAvailable = job.QuotaAvailable;
//            }

//            // ✅ GET RESUME FROM SHORTLIST (ONLY IF NEW RECORD)
//            if (model.Id == 0 && model.CandidateShortlistId != null)
//            {
//                var resume = (from cs in _context.CandidateShortlists
//                              join rb in _context.ResumeBanks
//                              on cs.ResumeId equals rb.Id
//                              where cs.Id == model.CandidateShortlistId
//                              select rb.ResumePath).FirstOrDefault();

//                model.DocumentPath = resume;
//            }

//            // ✅ FILE UPLOAD (UPDATE OR NEW)
//            if (DocumentFile != null && DocumentFile.Length > 0)
//            {
//                var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

//                if (!Directory.Exists(folder))
//                    Directory.CreateDirectory(folder);

//                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(DocumentFile.FileName);
//                var filePath = Path.Combine(folder, fileName);

//                using (var stream = new FileStream(filePath, FileMode.Create))
//                {
//                    await DocumentFile.CopyToAsync(stream);
//                }

//                model.DocumentPath = "/uploads/" + fileName;
//            }
//            else
//            {
//                // ✅ KEEP OLD RESUME IN EDIT MODE
//                if (model.Id != 0)
//                {
//                    var existing = await _context.CandidateInterviewTrackers
//                                        .AsNoTracking()
//                                        .FirstOrDefaultAsync(x => x.Id == model.Id);

//                    if (existing != null)
//                        model.DocumentPath = existing.DocumentPath;
//                }
//            }

//            // ✅ SAVE
//            if (model.Id == 0)
//            {
//                model.CreatedDate = DateTime.Now;
//                await _context.CandidateInterviewTrackers.AddAsync(model);
//            }
//            else
//            {
//                _context.CandidateInterviewTrackers.Update(model);
//            }

//            await _context.SaveChangesAsync();

//            TempData["Success"] = "Saved Successfully";

//            return RedirectToAction("Index");
//        }


//        public IActionResult Delete(int id)
//        {
//            var data = _context.CandidateInterviewTrackers.Find(id);

//            if (data != null)
//            {
//                _context.CandidateInterviewTrackers.Remove(data);
//                _context.SaveChanges();
//            }

//            TempData["Success"] = "Deleted Successfully";

//            return RedirectToAction("Index");
//        }

//        private async Task LoadJobs()
//        {
//            ViewBag.JobList = new SelectList(
//                _context.JobVacancyRequests
//                .Select(x => new
//                {
//                    x.Id,
//                    x.JobTitle
//                }),
//                "Id",
//                "JobTitle"
//            );

//            ViewBag.Nationality = await _dropdownService.GetNationalitySelectList();
//        }

//        private async Task LoadCandidateShortlists()
//        {
//            ViewBag.CandidateList = new SelectList(
//                await _context.CandidateShortlists
//                    .Where(x => x.Status == 1) // optional (only shortlisted)
//                    .Select(x => new
//                    {
//                        x.Id,
//                        DisplayName = x.CandidateName + " (" + x.JobCode + ")"
//                    })
//                    .ToListAsync(),
//                "Id",
//                "DisplayName"
//            );
//        }


//        // GET JOB DETAILS
//        [HttpGet]
//        public JsonResult GetJobDetails(int jobId)
//        {
//            var job = _context.JobVacancyRequests
//                .Where(x => x.Id == jobId)
//                .Select(x => new
//                {
//                    jobCode = x.JobCode,
//                    jobName = x.JobTitle,
//                    planNumber = x.RecruitmentPlanNumber,
//                    quota = x.QuotaAvailable,
//                    jobType = x.JobLocationType   // ✅ IMPORTANT
//                })
//                .FirstOrDefault();

//            return Json(job);
//        }


//        [HttpGet]
//        public JsonResult GetCandidateResume(int shortlistId)
//        {
//            var data = (from cs in _context.CandidateShortlists
//                        join rb in _context.ResumeBanks
//                        on cs.ResumeId equals rb.Id
//                        where cs.Id == shortlistId
//                        select new
//                        {
//                            resumePath = rb.ResumePath
//                        }).FirstOrDefault();

//            return Json(data);
//        }
//    }
//}