using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace HRMS2.Controllers.Recruitment
{
    public class RecruitmentCostAnalysisController : Controller
    {
        private readonly HRMSDbContext _context;

        public RecruitmentCostAnalysisController(HRMSDbContext context)
        {
            _context = context;
        }

        // =============================
        // LIST PAGE
        // =============================
        public IActionResult Index()
        {
            var list = _context.RecruitmentCostAnalyses
                        .OrderByDescending(x => x.Id)
                        .ToList();

            return View(list);
        }

        // =============================
        // CREATE (Used for Edit also)
        // =============================
        public IActionResult Create(int? id)
        {
            RecruitmentCostAnalysis model = new RecruitmentCostAnalysis();

            if (id != null)
            {
                model = _context.RecruitmentCostAnalyses.Find(id);

                if (model == null)
                    return NotFound();
            }

            return View(model);
        }

        // =============================
        // INSERT OR UPDATE
        // =============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(RecruitmentCostAnalysis model)
        {
            if (ModelState.IsValid)
            {
                // Auto Calculate Total
                model.TotalCost =
                    (model.AgencyFee ?? 0) +
                    (model.VisaFee ?? 0) +
                    (model.MedicalCost ?? 0) +
                    (model.TicketCost ?? 0) +
                    (model.GovtCharges ?? 0);

                if (model.Id == 0)
                {
                    model.CreatedDate = DateTime.Now;
                    _context.RecruitmentCostAnalyses.Add(model);
                    TempData["Success"] = "Saved Successfully!";
                }
                else
                {
                    _context.RecruitmentCostAnalyses.Update(model);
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
            var data = _context.RecruitmentCostAnalyses.Find(id);

            if (data == null)
                return NotFound();

            _context.RecruitmentCostAnalyses.Remove(data);
            _context.SaveChanges();

            TempData["Success"] = "Deleted Successfully!";
            return RedirectToAction("Index");
        }
    }
}
