//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;
//using System.IO;

//namespace HRMS2.Controllers
//{
//    public class CandidateInfoController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public CandidateInfoController(HRMSDbContext context)
//        {
//            _context = context;
//        }

//        // GET
//        public async Task<IActionResult> Index(int? countryId)
//        {
//            var model = new CandidateInfoViewModel();

//            ViewBag.CountryList = new SelectList(await _context.Countries.ToListAsync(), "Id", "Name");
//            ViewBag.CompanyList = new SelectList(await _context.CompanyMasters.ToListAsync(), "CompanyId", "CompanyName");

//            if (countryId.HasValue)
//            {
//                model.Candidate.CountryId = countryId.Value;

//                model.VisaStages = await _context.VisaStageMasters
//                    .Where(x => x.CountryId == countryId.Value)
//                    .OrderBy(x => x.StageSequence)
//                    .ToListAsync();
//            }

//            return View(model);
//        }

//        // POST
//        [HttpPost]
//        public async Task<IActionResult> Index(CandidateInfoViewModel model)
//        {
//            ViewBag.CountryList = new SelectList(await _context.Countries.ToListAsync(), "Id", "Name");
//            ViewBag.CompanyList = new SelectList(await _context.CompanyMasters.ToListAsync(), "CompanyId", "CompanyName");

//            if (!ModelState.IsValid)
//            {
//                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
//                {
//                    Console.WriteLine(error.ErrorMessage);
//                }

//                return View(model);
//            }

//            // SAVE FILE
//            if (model.DocumentUpload != null)
//            {
//                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

//                if (!Directory.Exists(folder))
//                    Directory.CreateDirectory(folder);

//                string fileName = Guid.NewGuid().ToString() +
//                                  Path.GetExtension(model.DocumentUpload.FileName);

//                string filePath = Path.Combine(folder, fileName);

//                using (var stream = new FileStream(filePath, FileMode.Create))
//                {
//                    await model.DocumentUpload.CopyToAsync(stream);
//                }

//                model.Candidate.FilePath = "/uploads/" + fileName;
//            }

//            _context.CandidateInfos.Add(model.Candidate);
//            await _context.SaveChangesAsync();

//            TempData["Success"] = "Saved Successfully!";
//            return RedirectToAction("Index");
//        }


//        // LIST PAGE
//        public async Task<IActionResult> List()
//        {
//            var data = await _context.CandidateInfos
//                .Include(x => x.Country)
//                .Include(x => x.Company)
//                .OrderByDescending(x => x.Id)
//                .ToListAsync();

//            return View(data);
//        }

//        // GET: Edit
//        public async Task<IActionResult> Edit(int id)
//        {
//            var data = await _context.CandidateInfos.FindAsync(id);

//            if (data == null)
//                return NotFound();

//            var model = new CandidateInfoViewModel
//            {
//                Candidate = data,
//                VisaStages = await _context.VisaStageMasters
//                    .Where(x => x.CountryId == data.CountryId)
//                    .OrderBy(x => x.StageSequence)
//                    .ToListAsync()
//            };

//            ViewBag.CountryList = new SelectList(await _context.Countries.ToListAsync(),
//                "Id", "Name", data.CountryId);

//            ViewBag.CompanyList = new SelectList(await _context.CompanyMasters.ToListAsync(),
//                "CompanyId", "CompanyName", data.CompanyId);

//            return View("Index", model);
//        }

//        [HttpPost]
//        public async Task<IActionResult> Edit(CandidateInfoViewModel model)
//        {
//            ViewBag.CountryList = new SelectList(await _context.Countries.ToListAsync(), "Id", "Name");
//            ViewBag.CompanyList = new SelectList(await _context.CompanyMasters.ToListAsync(), "CompanyId", "CompanyName");

//            if (!ModelState.IsValid)
//                return View("Index", model);

//            var existing = await _context.CandidateInfos.FindAsync(model.Candidate.Id);

//            if (existing == null)
//                return NotFound();

//            existing.CountryId = model.Candidate.CountryId;
//            existing.Name = model.Candidate.Name;
//            existing.Nationality = model.Candidate.Nationality;
//            existing.CompanyId = model.Candidate.CompanyId;
//            existing.FeeAmount = model.Candidate.FeeAmount;
//            existing.PaidBy = model.Candidate.PaidBy;
//            existing.Remarks = model.Candidate.Remarks;

//            // Update file if new uploaded
//            if (model.DocumentUpload != null)
//            {
//                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

//                if (!Directory.Exists(folder))
//                    Directory.CreateDirectory(folder);

//                string fileName = Guid.NewGuid().ToString() +
//                                  Path.GetExtension(model.DocumentUpload.FileName);

//                string filePath = Path.Combine(folder, fileName);

//                using (var stream = new FileStream(filePath, FileMode.Create))
//                {
//                    await model.DocumentUpload.CopyToAsync(stream);
//                }

//                existing.FilePath = "/uploads/" + fileName;
//            }

//            await _context.SaveChangesAsync();

//            TempData["Success"] = "Record Updated Successfully!";
//            return RedirectToAction("List");
//        }


//        [HttpPost]
//        public async Task<IActionResult> Delete(int id)
//        {
//            var data = await _context.CandidateInfos.FindAsync(id);

//            if (data == null)
//                return NotFound();

//            // Delete file from folder (optional but recommended)
//            if (!string.IsNullOrEmpty(data.FilePath))
//            {
//                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", data.FilePath.TrimStart('/'));
//                if (System.IO.File.Exists(filePath))
//                {
//                    System.IO.File.Delete(filePath);
//                }
//            }

//            _context.CandidateInfos.Remove(data);
//            await _context.SaveChangesAsync();

//            TempData["Success"] = "Record Deleted Successfully!";
//            return RedirectToAction("List");
//        }

//    }
//}



using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class CandidateInfoController : Controller
    {
        private readonly HRMSDbContext _context;

        public CandidateInfoController(HRMSDbContext context)
        {
            _context = context;
        }

        // ================= GET =================
        public async Task<IActionResult> Index(int? countryId)
        {
            var model = new CandidateInfoViewModel();

            ViewBag.CountryList = new SelectList(await _context.Countries.ToListAsync(), "Id", "Name");
            ViewBag.CompanyList = new SelectList(await _context.CompanyMasters.ToListAsync(), "CompanyId", "CompanyName");

            if (countryId.HasValue)
            {
                model.Candidate.CountryId = countryId.Value;

                model.VisaStages = await _context.VisaStageMasters
                    .Where(x => x.CountryId == countryId.Value)
                    .OrderBy(x => x.StageSequence)
                    .ToListAsync();
            }

            return View(model);
        }

        // ================= CREATE =================
        [HttpPost]
        public async Task<IActionResult> Index(CandidateInfoViewModel model)
        {
            ViewBag.CountryList = new SelectList(await _context.Countries.ToListAsync(), "Id", "Name");
            ViewBag.CompanyList = new SelectList(await _context.CompanyMasters.ToListAsync(), "CompanyId", "CompanyName");

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                foreach (var error in errors)
                {
                    Console.WriteLine(error); // Debug
                }

                return View(model); // 🔥 RETURN MUST BE INSIDE IF
            }

            // SAVE FILE
            if (model.DocumentUpload != null)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid() +
                                  Path.GetExtension(model.DocumentUpload.FileName);

                string filePath = Path.Combine(folder, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await model.DocumentUpload.CopyToAsync(stream);

                model.Candidate.FilePath = "/uploads/" + fileName;
            }

            // SAVE CANDIDATE
            _context.CandidateInfos.Add(model.Candidate);
            await _context.SaveChangesAsync();

            // SAVE MULTIPLE VISA STAGES
            if (model.SelectedStages != null && model.SelectedStages.Any())
            {
                foreach (var stage in model.SelectedStages)
                {
                    var data = new CandidateVisaStage
                    {
                        CandidateId = model.Candidate.Id,
                        StageId = stage.StageId,
                        Status = stage.Status,
                        Remark = stage.Remark
                    };

                    _context.CandidateVisaStages.Add(data);
                }

                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Saved Successfully!";
            return RedirectToAction("List");
        }

        // ================= LIST =================
        public async Task<IActionResult> List()
        {
            var data = await _context.CandidateInfos
                .Include(x => x.Country)
                .Include(x => x.Company)
                .OrderByDescending(x => x.Id)
                .ToListAsync();

            return View(data);
        }

        // ================= EDIT GET =================
        public async Task<IActionResult> Edit(int id)
        {
            var data = await _context.CandidateInfos.FindAsync(id);
            if (data == null)
                return NotFound();

            var model = new CandidateInfoViewModel
            {
                Candidate = data,
                VisaStages = await _context.VisaStageMasters
                    .Where(x => x.CountryId == data.CountryId)
                    .OrderBy(x => x.StageSequence)
                    .ToListAsync(),

                SelectedStages = await _context.CandidateVisaStages
                    .Where(x => x.CandidateId == id)
                    .ToListAsync()
            };

            ViewBag.CountryList = new SelectList(await _context.Countries.ToListAsync(),
                "Id", "Name", data.CountryId);

            ViewBag.CompanyList = new SelectList(await _context.CompanyMasters.ToListAsync(),
                "CompanyId", "CompanyName", data.CompanyId);

            return View("Index", model);
        }

        // ================= EDIT POST =================
        [HttpPost]
        public async Task<IActionResult> Edit(CandidateInfoViewModel model)
        {
            ViewBag.CountryList = new SelectList(await _context.Countries.ToListAsync(), "Id", "Name");
            ViewBag.CompanyList = new SelectList(await _context.CompanyMasters.ToListAsync(), "CompanyId", "CompanyName");

            if (!ModelState.IsValid)
                return View("Index", model);

            var existing = await _context.CandidateInfos.FindAsync(model.Candidate.Id);
            if (existing == null)
                return NotFound();

            // UPDATE CANDIDATE
            existing.CountryId = model.Candidate.CountryId;
            existing.Name = model.Candidate.Name;
            existing.Nationality = model.Candidate.Nationality;
            existing.CompanyId = model.Candidate.CompanyId;
            existing.FeeAmount = model.Candidate.FeeAmount;
            existing.PaidBy = model.Candidate.PaidBy;
            existing.Remarks = model.Candidate.Remarks;

            // UPDATE FILE
            if (model.DocumentUpload != null)
            {
                string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid() +
                                  Path.GetExtension(model.DocumentUpload.FileName);

                string filePath = Path.Combine(folder, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await model.DocumentUpload.CopyToAsync(stream);

                existing.FilePath = "/uploads/" + fileName;
            }

            // REMOVE OLD STAGES
            var oldStages = _context.CandidateVisaStages
                .Where(x => x.CandidateId == model.Candidate.Id);

            _context.CandidateVisaStages.RemoveRange(oldStages);

            // ADD UPDATED STAGES
            if (model.SelectedStages != null && model.SelectedStages.Any())
            {
                foreach (var stage in model.SelectedStages)
                {
                    _context.CandidateVisaStages.Add(new CandidateVisaStage
                    {
                        CandidateId = model.Candidate.Id,
                        StageId = stage.StageId,
                        Status = stage.Status,
                        Remark = stage.Remark
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Record Updated Successfully!";
            return RedirectToAction("List");
        }

        // ================= DELETE =================
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var data = await _context.CandidateInfos.FindAsync(id);
            if (data == null)
                return NotFound();

            // REMOVE STAGES FIRST
            var stages = _context.CandidateVisaStages
                .Where(x => x.CandidateId == id);

            _context.CandidateVisaStages.RemoveRange(stages);

            _context.CandidateInfos.Remove(data);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Record Deleted Successfully!";
            return RedirectToAction("List");
        }
    }
}