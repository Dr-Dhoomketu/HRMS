using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers.Recruitment
{
    public class InterviewEvaluationController : Controller
    {
        private readonly HRMSDbContext _context;

        public InterviewEvaluationController(HRMSDbContext context)
        {
            _context = context;
        }

        // ================= LIST =================
       
        public async Task<IActionResult> Index()
        {
            var data = await (
                from i in _context.InterviewEvaluations

                join e in _context.EmploymentDetails
                on i.EmployeeId equals e.EmployeeId into emp
                from e in emp.DefaultIfEmpty()

                join j in _context.JobVacancyRequests
                on Convert.ToInt32(i.JobId) equals j.Id

                select new
                {
                    Interview = i,
                    JoiningDate = e.DateOfJoining,
                    Country = j.Country
                }

            ).ToListAsync();

            return View(data);
        }

        // ================= CREATE / EDIT =================
        public async Task<IActionResult> Create(int? id)
        {
            await LoadCandidates();

            ViewBag.JobList = await _context.JobVacancyRequests
                .Select(x => new { x.Id, x.JobTitle })
                .ToListAsync();

            InterviewEvaluation model = new InterviewEvaluation();

            if (id != null && id > 0)
            {
                model = await _context.InterviewEvaluations
                    .FirstOrDefaultAsync(x => x.Id == id);

                ViewBag.Rounds = await _context.InterviewRounds
                    .Where(x => x.InterviewEvaluationId == id)
                    .OrderBy(x => x.RoundNumber)
                    .ToListAsync();
            }


            return View(model);
        }

        public async Task<IActionResult> OfferLetter(int id)
        {
            var data = await _context.InterviewEvaluations
                .FirstOrDefaultAsync(x => x.Id == id);

            var candidate = await _context.CandidateShortlists
                .FirstOrDefaultAsync(x => x.CandidateName == data.CandidateName);

            var company = await _context.CompanyMasters
                .FirstOrDefaultAsync(x => x.IsActive == true);

            var template = await _context.LetterTemplates
                .FirstOrDefaultAsync(x => x.TemplateType == "Offer");

            var model = new OfferLetterVM
            {
                CandidateName = candidate?.CandidateName,
                //FatherName = candidate?.FatherName,
                //Address = candidate?.Address,
                //City = candidate?.City,
                //State = candidate?.State,
                //PinCode = candidate?.PinCode,
                FirstName = candidate?.CandidateName?.Split(' ')[0],

                Position = data?.KnowledgeType,
                //JoiningDate = data?.JoiningDate?.ToString("dd MMM yyyy"),
                Date = DateTime.Now.ToString("dd MMM yyyy"),

                CompanyLogo = company?.LogoPath,

                CompanyHeader =
                    company.CompanyName + "\n" +
                    company.AddressLine1 + "\n" +
                    company.Email + " | " + company.PhoneNumber,

                // template
                Title = template?.Title,
                CandidateBlock = template?.CandidateBlock,
                Content = template?.Content,
                DocumentList = template?.DocumentList,
                FooterText = template?.FooterText,
                SignatureBlock = template?.SignatureBlock
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveTemplate(OfferLetterVM model)
        {
            var template = await _context.LetterTemplates
                .FirstOrDefaultAsync(x => x.TemplateType == "Offer");

            if (template == null)
            {
                template = new LetterTemplate();
                _context.LetterTemplates.Add(template);
            }

            template.TemplateType = "Offer";
            template.Title = model.Title;
            template.Content = model.Content;
            template.DocumentList = model.DocumentList;
            template.FooterText = model.FooterText;
            template.SignatureBlock = model.SignatureBlock;
            template.CandidateBlock = model.CandidateBlock;

            await _context.SaveChangesAsync();

            TempData["msg"] = "Template Saved Successfully";

            return RedirectToAction("Index");
        }



        [HttpPost]
        public IActionResult OfferLetterPreview(OfferLetterVM model)
        {
            model.CandidateBlock ??= "";
            model.CandidateName ??= "";
            model.Content ??= "";
            model.Position ??= "";
            model.JoiningDate ??= "";
            model.SignatureBlock ??= "";


            return View("~/Views/InterviewEvaluation/OfferLetterPreview.cshtml", model);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InterviewEvaluation model)
        {
            // take rounds in temp list (IMPORTANT FIX)
            var rounds = model.Rounds?.ToList();

            // detach rounds from model to avoid EF tracking conflict
            model.Rounds = null;

            if (!ModelState.IsValid)
            {
                await LoadCandidates();

                ViewBag.JobList = await _context.JobVacancyRequests
                    .Select(x => new { x.Id, x.JobTitle })
                    .ToListAsync();

                return View(model);
            }

            // ================= SAVE / UPDATE MAIN =================
            if (model.Id == 0)
            {
                _context.InterviewEvaluations.Add(model);
                await _context.SaveChangesAsync();
            }
            else
            {
                _context.InterviewEvaluations.Update(model);
                await _context.SaveChangesAsync();

                var oldRounds = await _context.InterviewRounds
                    .Where(x => x.InterviewEvaluationId == model.Id)
                    .ToListAsync();

                _context.InterviewRounds.RemoveRange(oldRounds);
                await _context.SaveChangesAsync();
            }

            // ================= SAVE ROUNDS =================
            if (rounds != null && rounds.Any())
            {
                foreach (var item in rounds)
                {
                    if (string.IsNullOrWhiteSpace(item.InterviewerName) &&
                        item.TechnicalScore == null &&
                        item.CommunicationScore == null &&
                        string.IsNullOrWhiteSpace(item.RoundStatus) &&
                        string.IsNullOrWhiteSpace(item.Remarks))
                    {
                        continue;
                    }

                    var round = new InterviewRound
                    {
                        InterviewEvaluationId = model.Id,
                        RoundNumber = item.RoundNumber,
                        InterviewerName = item.InterviewerName,
                        TechnicalScore = item.TechnicalScore,
                        CommunicationScore = item.CommunicationScore,
                        RoundStatus = item.RoundStatus,
                        Remarks = item.Remarks
                    };

                    _context.InterviewRounds.Add(round);
                }

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult AppointmentLetter(OfferLetterVM model)
        {
            model.CompanyHeader ??= "";
            model.Title ??= "";
            model.CandidateBlock ??= "";
            model.Content ??= "";
            model.DocumentList ??= "";
            model.FooterText ??= "";
            model.SignatureBlock ??= "";

            return View(model);
        }

        public async Task<IActionResult> AppointmentLetter(int id)
        {
            var data = await _context.InterviewEvaluations
                .FirstOrDefaultAsync(x => x.Id == id);

            if (data == null)
                return NotFound();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(x => x.Id == data.EmployeeId);

            var employment = await _context.EmploymentDetails
                .FirstOrDefaultAsync(x => x.EmployeeId == data.EmployeeId);

            var company = await _context.CompanyMasters
                .FirstOrDefaultAsync(x => x.IsActive == true);

            var template = await _context.LetterTemplates
                .FirstOrDefaultAsync(x => x.TemplateType == "Appointment");

            var model = new OfferLetterVM
            {
                CandidateName = employee?.FirstName + " " + employee?.LastName,
                FirstName = employee?.FirstName,

                Position = data?.KnowledgeType,

                JoiningDate = employment?.DateOfJoining?.ToString("dd MMM yyyy"),

                Date = DateTime.Now.ToString("dd MMM yyyy"),

                CompanyLogo = company?.LogoPath,

                CompanyHeader =
                    (company?.CompanyName ?? "") + "\n" +
                    (company?.AddressLine1 ?? "") + "\n" +
                    (company?.Email ?? "") + " | " + (company?.PhoneNumber ?? ""),

                Title = template?.Title,
                CandidateBlock = template?.CandidateBlock,
                Content = template?.Content,
                DocumentList = template?.DocumentList,
                FooterText = template?.FooterText,
                SignatureBlock = template?.SignatureBlock,

                // salary defaults
                BasicMonthly = 0,
                HRAMonthly = 0,
                PPAMonthly = 0,
                FunctionalMonthly = 0,
                SpecialMonthly = 0
            };

            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> SaveAppointmentTemplate(OfferLetterVM model)
        {
            var template = await _context.LetterTemplates
                .FirstOrDefaultAsync(x => x.TemplateType == "Appointment");

            if (template == null)
            {
                template = new LetterTemplate();
                _context.LetterTemplates.Add(template);
            }

            template.TemplateType = "Appointment";
            template.Title = model.Title;
            template.Content = model.Content;
            template.DocumentList = model.DocumentList;
            template.FooterText = model.FooterText;
            template.SignatureBlock = model.SignatureBlock;
            template.CandidateBlock = model.CandidateBlock;

            await _context.SaveChangesAsync();

            TempData["msg"] = "Appointment Template Saved";

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> AppointmentTemplate(int id)
        {
            var data = await _context.InterviewEvaluations
                .FirstOrDefaultAsync(x => x.Id == id);

            var employee = await _context.Employees
                .FirstOrDefaultAsync(x => x.Id == data.EmployeeId);

            var employment = await _context.EmploymentDetails
                .FirstOrDefaultAsync(x => x.EmployeeId == data.EmployeeId);

            var company = await _context.CompanyMasters
                .FirstOrDefaultAsync(x => x.IsActive == true);

            var template = await _context.LetterTemplates
                .FirstOrDefaultAsync(x => x.TemplateType == "Appointment");

            var model = new OfferLetterVM
            {
                CandidateName = employee?.FirstName + " " + employee?.LastName,
                FirstName = employee?.FirstName,

                Position = data?.KnowledgeType,
                JoiningDate = employment?.DateOfJoining?.ToString("dd MMM yyyy"),
                Date = DateTime.Now.ToString("dd MMM yyyy"),

                CompanyLogo = company?.LogoPath,

                CompanyHeader =
                    company.CompanyName + "\n" +
                    company.AddressLine1 + "\n" +
                    company.Email + " | " + company.PhoneNumber,

                Title = template?.Title,
                CandidateBlock = template?.CandidateBlock,
                Content = template?.Content,
                DocumentList = template?.DocumentList,
                FooterText = template?.FooterText,
                SignatureBlock = template?.SignatureBlock
            };

            return View(model);
        }


        [HttpPost]
        public IActionResult AppointmentPreview(OfferLetterVM model)
        {
            return View("~/Views/InterviewEvaluation/AppointmentLetter.cshtml", model);
        }


        public async Task<IActionResult> Delete(int id)
        {
            var model = await _context.InterviewEvaluations.FindAsync(id);

            var rounds = _context.InterviewRounds
                .Where(x => x.InterviewEvaluationId == id);

            _context.InterviewRounds.RemoveRange(rounds);
            _context.InterviewEvaluations.Remove(model);

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // ================= LOAD =================
        private async Task LoadCandidates()
        {
            ViewBag.CandidateList = await _context.CandidateShortlists
                .Where(x => x.Status == 1)
                .Select(x => new
                {
                    x.Id,
                    Name = x.CandidateName
                }).ToListAsync();
        }

        // ================= GET ROUNDS =================
        public JsonResult GetJobRounds(int jobId)
        {
            var rounds = _context.JobVacancyRequests
                .Where(x => x.Id == jobId)
                .Select(x => x.RoundOfInterview)
                .FirstOrDefault();

            return Json(rounds);
        }
    }
}





//using HRMS2.Data;
//using HRMS2.Models;
//using HRMS2.ViewModels;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//namespace HRMS2.Controllers.Recruitment
//{
//    public class InterviewEvaluationController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public InterviewEvaluationController(HRMSDbContext context)
//        {
//            _context = context;
//        }

//        // ================= LIST =================
//        //public async Task<IActionResult> Index()
//        //{
//        //    var data = await (from i in _context.InterviewEvaluations
//        //                      join e in _context.EmploymentDetails
//        //                      on i.EmployeeId equals e.EmployeeId into emp
//        //                      from e in emp.DefaultIfEmpty()
//        //                      select new InterviewEvaluation
//        //                      {
//        //                          Id = i.Id,
//        //                          CandidateName = i.CandidateName,
//        //                          ExperienceMatch = i.ExperienceMatch,
//        //                          SkillFit = i.SkillFit,
//        //                          Recommended = i.Recommended,

//        //                          JoiningDate = e.DateOfJoining,
//        //                          EmployeeId = i.EmployeeId
//        //                      }).ToListAsync();

//        //    return View(data);
//        //}
//        public async Task<IActionResult> Index()
//        {
//            var data = await (
//                from i in _context.InterviewEvaluations

//                join e in _context.EmploymentDetails
//                on i.EmployeeId equals e.EmployeeId into emp
//                from e in emp.DefaultIfEmpty()

//                join j in _context.JobVacancyRequests
//                on Convert.ToInt32(i.JobId) equals j.Id

//                select new
//                {
//                    Interview = i,
//                    JoiningDate = e.DateOfJoining,
//                    Country = j.Country
//                }

//            ).ToListAsync();

//            return View(data);
//        }

//        // ================= CREATE / EDIT =================
//        public async Task<IActionResult> Create(int? id)
//        {
//            await LoadCandidates();

//            ViewBag.JobList = await _context.JobVacancyRequests
//                .Select(x => new { x.Id, x.JobTitle })
//                .ToListAsync();

//            InterviewEvaluation model = new InterviewEvaluation();

//            if (id != null && id > 0)
//            {
//                model = await _context.InterviewEvaluations
//                    .FirstOrDefaultAsync(x => x.Id == id);

//                ViewBag.Rounds = await _context.InterviewRounds
//                    .Where(x => x.InterviewEvaluationId == id)
//                    .OrderBy(x => x.RoundNumber)
//                    .ToListAsync();
//            }


//            return View(model);
//        }
//        public async Task<IActionResult> OfferLetter(int id)
//        {
//            var data = await _context.InterviewEvaluations
//                .FirstOrDefaultAsync(x => x.Id == id);

//            var candidate = await _context.CandidateShortlists
//                .FirstOrDefaultAsync(x => x.CandidateName == data.CandidateName);

//            var company = await _context.CompanyMasters
//                .FirstOrDefaultAsync(x => x.IsActive == true);

//            var template = await _context.LetterTemplates
//                .FirstOrDefaultAsync(x => x.TemplateType == "Offer");

//            var model = new OfferLetterVM
//            {
//                CandidateName = candidate?.CandidateName,
//                //FatherName = candidate?.FatherName,
//                //Address = candidate?.Address,
//                //City = candidate?.City,
//                //State = candidate?.State,
//                //PinCode = candidate?.PinCode,
//                FirstName = candidate?.CandidateName?.Split(' ')[0],

//                Position = data?.KnowledgeType,
//                //JoiningDate = data?.JoiningDate?.ToString("dd MMM yyyy"),
//                Date = DateTime.Now.ToString("dd MMM yyyy"),

//                CompanyLogo = company?.LogoPath,

//                CompanyHeader =
//                    company.CompanyName + "\n" +
//                    company.AddressLine1 + "\n" +
//                    company.Email + " | " + company.PhoneNumber,

//                // template
//                Title = template?.Title,
//                CandidateBlock = template?.CandidateBlock,
//                Content = template?.Content,
//                DocumentList = template?.DocumentList,
//                FooterText = template?.FooterText,
//                SignatureBlock = template?.SignatureBlock
//            };

//            return View(model);
//        }

//        [HttpPost]
//        public async Task<IActionResult> SaveTemplate(OfferLetterVM model)
//        {
//            var template = await _context.LetterTemplates
//                .FirstOrDefaultAsync(x => x.TemplateType == "Offer");

//            if (template == null)
//            {
//                template = new LetterTemplate();
//                _context.LetterTemplates.Add(template);
//            }

//            template.TemplateType = "Offer";
//            template.Title = model.Title;
//            template.Content = model.Content;
//            template.DocumentList = model.DocumentList;
//            template.FooterText = model.FooterText;
//            template.SignatureBlock = model.SignatureBlock;
//            template.CandidateBlock = model.CandidateBlock;

//            await _context.SaveChangesAsync();

//            TempData["msg"] = "Template Saved Successfully";

//            return RedirectToAction("Index");
//        }



//        [HttpPost]
//        public IActionResult OfferLetterPreview(OfferLetterVM model)
//        {
//            model.CandidateBlock ??= "";
//            model.CandidateName ??= "";
//            model.Content ??= "";
//            model.Position ??= "";
//            model.JoiningDate ??= "";
//            model.SignatureBlock ??= "";


//            return View("~/Views/InterviewEvaluation/OfferLetterPreview.cshtml", model);
//        }



//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(InterviewEvaluation model)
//        {
//            // take rounds in temp list (IMPORTANT FIX)
//            var rounds = model.Rounds?.ToList();

//            // detach rounds from model to avoid EF tracking conflict
//            model.Rounds = null;

//            if (!ModelState.IsValid)
//            {
//                await LoadCandidates();

//                ViewBag.JobList = await _context.JobVacancyRequests
//                    .Select(x => new { x.Id, x.JobTitle })
//                    .ToListAsync();

//                return View(model);
//            }

//            // ================= SAVE / UPDATE MAIN =================
//            if (model.Id == 0)
//            {
//                _context.InterviewEvaluations.Add(model);
//                await _context.SaveChangesAsync();
//            }
//            else
//            {
//                _context.InterviewEvaluations.Update(model);
//                await _context.SaveChangesAsync();

//                var oldRounds = await _context.InterviewRounds
//                    .Where(x => x.InterviewEvaluationId == model.Id)
//                    .ToListAsync();

//                _context.InterviewRounds.RemoveRange(oldRounds);
//                await _context.SaveChangesAsync();
//            }

//            // ================= SAVE ROUNDS =================
//            if (rounds != null && rounds.Any())
//            {
//                foreach (var item in rounds)
//                {
//                    if (string.IsNullOrWhiteSpace(item.InterviewerName) &&
//                        item.TechnicalScore == null &&
//                        item.CommunicationScore == null &&
//                        string.IsNullOrWhiteSpace(item.RoundStatus) &&
//                        string.IsNullOrWhiteSpace(item.Remarks))
//                    {
//                        continue;
//                    }

//                    var round = new InterviewRound
//                    {
//                        InterviewEvaluationId = model.Id,
//                        RoundNumber = item.RoundNumber,
//                        InterviewerName = item.InterviewerName,
//                        TechnicalScore = item.TechnicalScore,
//                        CommunicationScore = item.CommunicationScore,
//                        RoundStatus = item.RoundStatus,
//                        Remarks = item.Remarks
//                    };

//                    _context.InterviewRounds.Add(round);
//                }

//                await _context.SaveChangesAsync();
//            }

//            return RedirectToAction("Index");
//        }

//        [HttpPost]
//        public IActionResult AppointmentLetter(OfferLetterVM model)
//        {
//            model.CompanyHeader ??= "";
//            model.Title ??= "";
//            model.CandidateBlock ??= "";
//            model.Content ??= "";
//            model.DocumentList ??= "";
//            model.FooterText ??= "";
//            model.SignatureBlock ??= "";

//            return View(model);
//        }

//        public async Task<IActionResult> AppointmentLetter(int id)
//        {
//            var data = await _context.InterviewEvaluations
//                .FirstOrDefaultAsync(x => x.Id == id);

//            if (data == null)
//                return NotFound();

//            var employee = await _context.Employees
//                .FirstOrDefaultAsync(x => x.Id == data.EmployeeId);

//            var employment = await _context.EmploymentDetails
//                .FirstOrDefaultAsync(x => x.EmployeeId == data.EmployeeId);

//            var company = await _context.CompanyMasters
//                .FirstOrDefaultAsync(x => x.IsActive == true);

//            var template = await _context.LetterTemplates
//                .FirstOrDefaultAsync(x => x.TemplateType == "Appointment");

//            var model = new OfferLetterVM
//            {
//                CandidateName = employee?.FirstName + " " + employee?.LastName,
//                FirstName = employee?.FirstName,

//                Position = data?.KnowledgeType,

//                JoiningDate = employment?.DateOfJoining?.ToString("dd MMM yyyy"),

//                Date = DateTime.Now.ToString("dd MMM yyyy"),

//                CompanyLogo = company?.LogoPath,

//                CompanyHeader =
//                    (company?.CompanyName ?? "") + "\n" +
//                    (company?.AddressLine1 ?? "") + "\n" +
//                    (company?.Email ?? "") + " | " + (company?.PhoneNumber ?? ""),

//                Title = template?.Title,
//                CandidateBlock = template?.CandidateBlock,
//                Content = template?.Content,
//                DocumentList = template?.DocumentList,
//                FooterText = template?.FooterText,
//                SignatureBlock = template?.SignatureBlock,

//                // salary defaults
//                BasicMonthly = 0,
//                HRAMonthly = 0,
//                PPAMonthly = 0,
//                FunctionalMonthly = 0,
//                SpecialMonthly = 0
//            };

//            return View(model);
//        }


//        [HttpPost]
//        public async Task<IActionResult> SaveAppointmentTemplate(OfferLetterVM model)
//        {
//            var template = await _context.LetterTemplates
//                .FirstOrDefaultAsync(x => x.TemplateType == "Appointment");

//            if (template == null)
//            {
//                template = new LetterTemplate();
//                _context.LetterTemplates.Add(template);
//            }

//            template.TemplateType = "Appointment";
//            template.Title = model.Title;
//            template.Content = model.Content;
//            template.DocumentList = model.DocumentList;
//            template.FooterText = model.FooterText;
//            template.SignatureBlock = model.SignatureBlock;
//            template.CandidateBlock = model.CandidateBlock;

//            await _context.SaveChangesAsync();

//            TempData["msg"] = "Appointment Template Saved";

//            return RedirectToAction("Index");
//        }

//        public async Task<IActionResult> AppointmentTemplate(int id)
//        {
//            var data = await _context.InterviewEvaluations
//                .FirstOrDefaultAsync(x => x.Id == id);

//            var employee = await _context.Employees
//                .FirstOrDefaultAsync(x => x.Id == data.EmployeeId);

//            var employment = await _context.EmploymentDetails
//                .FirstOrDefaultAsync(x => x.EmployeeId == data.EmployeeId);

//            var company = await _context.CompanyMasters
//                .FirstOrDefaultAsync(x => x.IsActive == true);

//            var template = await _context.LetterTemplates
//                .FirstOrDefaultAsync(x => x.TemplateType == "Appointment");

//            var model = new OfferLetterVM
//            {
//                CandidateName = employee?.FirstName + " " + employee?.LastName,
//                FirstName = employee?.FirstName,

//                Position = data?.KnowledgeType,
//                JoiningDate = employment?.DateOfJoining?.ToString("dd MMM yyyy"),
//                Date = DateTime.Now.ToString("dd MMM yyyy"),

//                CompanyLogo = company?.LogoPath,

//                CompanyHeader =
//                    company.CompanyName + "\n" +
//                    company.AddressLine1 + "\n" +
//                    company.Email + " | " + company.PhoneNumber,

//                Title = template?.Title,
//                CandidateBlock = template?.CandidateBlock,
//                Content = template?.Content,
//                DocumentList = template?.DocumentList,
//                FooterText = template?.FooterText,
//                SignatureBlock = template?.SignatureBlock
//            };

//            return View(model);
//        }


//        [HttpPost]
//        public IActionResult AppointmentPreview(OfferLetterVM model)
//        {
//            return View("~/Views/InterviewEvaluation/AppointmentLetter.cshtml", model);
//        }


//        public async Task<IActionResult> Delete(int id)
//        {
//            var model = await _context.InterviewEvaluations.FindAsync(id);

//            var rounds = _context.InterviewRounds
//                .Where(x => x.InterviewEvaluationId == id);

//            _context.InterviewRounds.RemoveRange(rounds);
//            _context.InterviewEvaluations.Remove(model);

//            await _context.SaveChangesAsync();

//            return RedirectToAction("Index");
//        }

//        // ================= LOAD =================
//        private async Task LoadCandidates()
//        {
//            ViewBag.CandidateList = await _context.CandidateShortlists
//                .Where(x => x.Status == 1)
//                .Select(x => new
//                {
//                    x.Id,
//                    Name = x.CandidateName
//                }).ToListAsync();
//        }

//        // ================= GET ROUNDS =================
//        public JsonResult GetJobRounds(int jobId)
//        {
//            var rounds = _context.JobVacancyRequests
//                .Where(x => x.Id == jobId)
//                .Select(x => x.RoundOfInterview)
//                .FirstOrDefault();

//            return Json(rounds);
//        }
//    }
//}


