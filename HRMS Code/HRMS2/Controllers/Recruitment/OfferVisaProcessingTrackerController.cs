using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;

namespace HRMS2.Controllers.Recruitment
{
    public class OfferVisaProcessingTrackerController : Controller
    {
        private readonly HRMSDbContext _context;

        public OfferVisaProcessingTrackerController(HRMSDbContext context)
        {
            _context = context;
        }

        // =============================
        // LIST PAGE
        // =============================
        public IActionResult Index()
        {
            var list = _context.OfferVisaProcessingTrackers
                        .OrderByDescending(x => x.Id)
                        .ToList();

            return View(list);
        }

        // =============================
        // CREATE (Used for Edit also)
        // =============================
        public IActionResult Create(int? id)
        {
            OfferVisaProcessingTracker model = new OfferVisaProcessingTracker();

            if (id != null)
            {
                model = _context.OfferVisaProcessingTrackers.Find(id);

                if (model == null)
                    return NotFound();
            }
            ViewBag.CandidateList = _context.CandidateInterviewTrackers
     .Where(x => x.Selected == "Yes" && x.FinalStatus == "Selected")
     .Select(x => new SelectListItem
     {
         Value = x.Id.ToString(),   // Use ID (Very Important)
         Text = x.CandidateName + " - " + x.PassportNo
     })
     .ToList();


            return View(model);
        }

        // =============================
        // INSERT OR UPDATE
        // =============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(OfferVisaProcessingTracker model)
        {
            if (ModelState.IsValid)
            {
                if (model.Id == 0)
                {
                    model.CreatedDate = DateTime.Now;
                    _context.OfferVisaProcessingTrackers.Add(model);
                    TempData["Success"] = "Saved Successfully!";
                }
                else
                {
                    _context.OfferVisaProcessingTrackers.Update(model);
                    TempData["Success"] = "Updated Successfully!";
                }

                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(model);
        }

        // =============================
        // DELETE
        // =============================
        public IActionResult Delete(int id)
        {
            var data = _context.OfferVisaProcessingTrackers.Find(id);

            if (data == null)
                return NotFound();

            _context.OfferVisaProcessingTrackers.Remove(data);
            _context.SaveChanges();

            TempData["Success"] = "Deleted Successfully!";
            return RedirectToAction("Index");
        }
    }
}
