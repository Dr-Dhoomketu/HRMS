using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers.Recruitment
{
    public class CandidateOnboardingController : Controller
    {
        private readonly HRMSDbContext _context;

        public CandidateOnboardingController(HRMSDbContext context)
        {
            _context = context;
        }

        // ================= CREATE / EDIT GET =================

        public async Task<IActionResult> Create(int? id, int? candidateId)
        {
            CandidateOnboarding model;

            // ================= EDIT =================

            if (id != null && id > 0)
            {
                model = await _context.CandidateOnboardings
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (model == null)
                    return NotFound();

                var interviewData = await _context.InterviewEvaluations
                    .FirstOrDefaultAsync(x => x.Id == model.CandidateId);

                var jobData = await _context.JobVacancyRequests
                    .FirstOrDefaultAsync(x =>
                        x.Id == Convert.ToInt32(interviewData.JobId));

                // LOAD STAGES

                model.OnboardingStages = await _context.OnboardingStageMasters
                    .Where(x =>
                        x.CountryId == jobData.CountryId &&
                        x.CompanyId == jobData.CompanyId)
                    .OrderBy(x => x.StageSequence)
                    .ToListAsync();

                // LOAD SAVED STAGES

                model.SelectedStages = await _context.CandidateOnboardingStages
                    .Where(x => x.CandidateOnboardingId == model.Id)
                    .ToListAsync();

                return View(model);
            }

            // ================= CREATE =================

            var interview = await _context.InterviewEvaluations
                .FirstOrDefaultAsync(x => x.Id == candidateId);

            if (interview == null)
                return NotFound();

            // JOB DETAILS

            var job = await _context.JobVacancyRequests
                .FirstOrDefaultAsync(x =>
                    x.Id == Convert.ToInt32(interview.JobId));

            // RESUME DATA

            var resume = await _context.ResumeBanks
                .FirstOrDefaultAsync(x =>
                    x.CandidateName == interview.CandidateName);

            model = new CandidateOnboarding
            {
                CandidateId = interview.Id,

                FullName = interview.CandidateName,

                Gender = resume?.Gender,

                Experience = (int?)resume?.TotalExperience,


                OfferStatus = "Pending",

                OnboardingStages = await _context.OnboardingStageMasters
                    .Where(x =>
                        x.CountryId == job.CountryId &&
                        x.CompanyId == job.CompanyId)
                    .OrderBy(x => x.StageSequence)
                    .ToListAsync()
            };

            return View(model);
        }

        // ================= CREATE / EDIT POST =================

        [HttpPost]
        public async Task<IActionResult> Create(CandidateOnboarding model)
        {
            // ================= LOAD STAGES AGAIN =================

            var interview = await _context.InterviewEvaluations
                .FirstOrDefaultAsync(x => x.Id == model.CandidateId);

            if (interview != null)
            {
                var job = await _context.JobVacancyRequests
                    .FirstOrDefaultAsync(x =>
                        x.Id == Convert.ToInt32(interview.JobId));

                if (job != null)
                {
                    model.OnboardingStages = await _context.OnboardingStageMasters
                        .Where(x =>
                            x.CountryId == job.CountryId &&
                            x.CompanyId == job.CompanyId)
                        .OrderBy(x => x.StageSequence)
                        .ToListAsync();
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            // ================= CREATE =================

            if (model.Id == 0)
            {
                _context.CandidateOnboardings.Add(model);

                await _context.SaveChangesAsync();
            }

            // ================= EDIT =================

            else
            {
                var existing = await _context.CandidateOnboardings
                    .FirstOrDefaultAsync(x => x.Id == model.Id);

                if (existing == null)
                    return NotFound();

                existing.FullName = model.FullName;

                existing.Gender = model.Gender;

                existing.Experience = model.Experience;


                existing.OfferStatus = model.OfferStatus;

                existing.Remarks = model.Remarks;

                await _context.SaveChangesAsync();

                // REMOVE OLD STAGES

                var oldStages = _context.CandidateOnboardingStages
                    .Where(x => x.CandidateOnboardingId == model.Id);

                _context.CandidateOnboardingStages
                    .RemoveRange(oldStages);

                await _context.SaveChangesAsync();
            }

            // ================= SAVE STAGES =================

            if (model.SelectedStages != null &&
                model.SelectedStages.Any())
            {
                foreach (var item in model.SelectedStages)
                {
                    var data = new CandidateOnboardingStage
                    {
                        CandidateOnboardingId = model.Id == 0
                            ? model.Id
                            : model.Id,

                        StageId = item.StageId,

                        Status = item.Status,

                        Remark = item.Remark
                    };

                    _context.CandidateOnboardingStages.Add(data);
                }

                await _context.SaveChangesAsync();
            }

            TempData["Success"] =
                model.Id == 0
                ? "Onboarding Saved Successfully"
                : "Onboarding Updated Successfully";

            return RedirectToAction("List");
        }

        // ================= LIST =================

        public async Task<IActionResult> List()
        {
            var data = await _context.CandidateOnboardings
                .OrderByDescending(x => x.Id)
                .ToListAsync();

            return View(data);
        }

        // ================= DELETE =================

        public async Task<IActionResult> Delete(int id)
        {
            var onboarding = await _context.CandidateOnboardings
                .FirstOrDefaultAsync(x => x.Id == id);

            if (onboarding == null)
                return NotFound();

            // DELETE STAGES

            var stages = _context.CandidateOnboardingStages
                .Where(x => x.CandidateOnboardingId == id);

            _context.CandidateOnboardingStages
                .RemoveRange(stages);

            // DELETE MAIN

            _context.CandidateOnboardings
                .Remove(onboarding);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Onboarding Deleted Successfully";

            return RedirectToAction("List");
        }
    }
}


//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//namespace HRMS2.Controllers.Recruitment
//{
//    public class CandidateOnboardingController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public CandidateOnboardingController(HRMSDbContext context)
//        {
//            _context = context;
//        }

//        // ================= GET =================
//        public async Task<IActionResult> Create(int candidateId)
//        {
//            var interview = await _context.InterviewEvaluations
//                .FirstOrDefaultAsync(x => x.Id == candidateId);

//            if (interview == null)
//                return NotFound();

//            // GET JOB DETAILS

//            var job = await _context.JobVacancyRequests
//                .FirstOrDefaultAsync(x => x.Id == Convert.ToInt32(interview.JobId));

//            // GET RESUME BANK DATA

//            var resume = await _context.ResumeBanks
//                .FirstOrDefaultAsync(x => x.CandidateName == interview.CandidateName);

//            var model = new CandidateOnboarding
//            {
//                CandidateId = interview.Id,

//                FullName = interview.CandidateName,

//                // FROM RESUME BANK

//                Gender = resume?.Gender,

//                Experience = (int?)resume?.TotalExperience,

//                OfferStatus = "--Select--",

//                OnboardingStages = await _context.OnboardingStageMasters
//                    .Where(x =>
//                        x.CountryId == job.CountryId &&
//                        x.CompanyId == job.CompanyId)
//                    .OrderBy(x => x.StageSequence)
//                    .ToListAsync()
//            };

//            return View(model);
//        }

//        //public async Task<IActionResult> Create(int candidateId)
//        //{
//        //    var interview = await _context.InterviewEvaluations
//        //        .FirstOrDefaultAsync(x => x.Id == candidateId);

//        //    if (interview == null)
//        //        return NotFound();

//        //    // GET COUNTRY + COMPANY FROM JOB

//        //    var job = await _context.JobVacancyRequests
//        //        .FirstOrDefaultAsync(x => x.Id == Convert.ToInt32(interview.JobId));

//        //    var model = new CandidateOnboarding
//        //    {
//        //        CandidateId = interview.Id,
//        //        FullName = interview.CandidateName,

//        //        OnboardingStages = await _context.OnboardingStageMasters
//        //            .Where(x =>
//        //                x.CountryId == job.CountryId &&
//        //                x.CompanyId == job.CompanyId)
//        //            .OrderBy(x => x.StageSequence)
//        //            .ToListAsync()
//        //    };

//        //    return View(model);
//        //}

//        // ================= POST =================

//        [HttpPost]
//        public async Task<IActionResult> Create(CandidateOnboarding model)
//        {
//            if (!ModelState.IsValid)
//                return View(model);

//            _context.CandidateOnboardings.Add(model);

//            await _context.SaveChangesAsync();

//            // SAVE STAGES

//            if (model.SelectedStages != null &&
//                model.SelectedStages.Any())
//            {
//                foreach (var item in model.SelectedStages)
//                {
//                    var data = new CandidateOnboardingStage
//                    {
//                        CandidateOnboardingId = model.Id,
//                        StageId = item.StageId,
//                        Status = item.Status,
//                        Remark = item.Remark
//                    };

//                    _context.CandidateOnboardingStages.Add(data);
//                }

//                await _context.SaveChangesAsync();
//            }

//            TempData["Success"] = "Onboarding Saved Successfully";

//            return RedirectToAction("List");
//        }

//        // ================= LIST =================

//        public async Task<IActionResult> List()
//        {
//            var data = await _context.CandidateOnboardings
//                .OrderByDescending(x => x.Id)
//                .ToListAsync();

//            return View(data);
//        }
//    }
//}

