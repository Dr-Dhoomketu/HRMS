using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class VisaStageMasterController : Controller
    {
        private readonly HRMSDbContext _context;

        public VisaStageMasterController(HRMSDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string tab = "onboarding")
        {
            LoadDropdownData();

            var visaStages = await _context.VisaStageMasters
                .Include(x => x.Country)
                .OrderBy(x => x.CountryId)
                .ThenBy(x => x.StageSequence)
                .ToListAsync();

            var onboardingStages = await _context.OnboardingStageMasters
                .Include(x => x.Country)
                .OrderBy(x => x.CountryId)
                .ThenBy(x => x.StageSequence)
                .ToListAsync();

            ViewBag.OnboardingStages = onboardingStages;

            ViewBag.CompanyLookup = await _context.CompanyMasters
                .ToDictionaryAsync(x => x.CompanyId, x => x.CompanyName);


            return View(visaStages);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VisaStageMaster model)
        {
            if (model.StageId > 0)
            {
                var existing = await _context.VisaStageMasters.FindAsync(model.StageId);

                if (existing != null)
                {
                    existing.CountryId = model.CountryId;
                    existing.CompanyId = model.CompanyId;
                    existing.StageName = model.StageName;

                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                var maxSequence = await _context.VisaStageMasters
                    .Where(x => x.CountryId == model.CountryId)
                    .MaxAsync(x => (int?)x.StageSequence) ?? 0;

                model.StageSequence = maxSequence + 1;

                _context.VisaStageMasters.Add(model);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index), new { tab = "visa" }); // ✅ stay on visa
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOnboarding(OnboardingStageMaster model)
        {
            if (model.StageId > 0)
            {
                var existing = await _context.OnboardingStageMasters.FindAsync(model.StageId);

                if (existing != null)
                {
                    existing.CountryId = model.CountryId;
                    existing.CompanyId = model.CompanyId;
                    existing.StageName = model.StageName;

                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                var maxSequence = await _context.OnboardingStageMasters
                    .Where(x => x.CountryId == model.CountryId)
                    .MaxAsync(x => (int?)x.StageSequence) ?? 0;

                model.StageSequence = maxSequence + 1;

                _context.OnboardingStageMasters.Add(model);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index), new { tab = "onboarding" }); // ✅ stay on onboarding
        }

        private void LoadDropdownData()
        {
            ViewBag.Countries = new SelectList(_context.Countries, "Id", "Name");
            ViewBag.CompanyList = new SelectList(_context.CompanyMasters, "CompanyId", "CompanyName");
        }
    }
}





//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;

//namespace HRMS2.Controllers
//{
//    public class VisaStageMasterController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public VisaStageMasterController(HRMSDbContext context)
//        {
//            _context = context;
//        }

//        public async Task<IActionResult> Index()
//        {
//            LoadDropdownData();

//            var visaStages = await _context.VisaStageMasters
//                .Include(x => x.Country)
//                .OrderBy(x => x.CountryId)
//                .ThenBy(x => x.StageSequence)
//                .ToListAsync();

//            var onboardingStages = await _context.OnboardingStageMasters
//                .Include(x => x.Country)
//                .OrderBy(x => x.CountryId)
//                .ThenBy(x => x.StageSequence)
//                .ToListAsync();

//            ViewBag.OnboardingStages = onboardingStages;

//            ViewBag.CompanyLookup = await _context.CompanyMasters
//                .ToDictionaryAsync(x => x.CompanyId, x => x.CompanyName);

//            return View(visaStages);
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(VisaStageMaster model)
//        {
//            if (model.StageId > 0)
//            {
//                var existing = await _context.VisaStageMasters.FindAsync(model.StageId);

//                if (existing != null)
//                {
//                    existing.CountryId = model.CountryId;
//                    existing.CompanyId = model.CompanyId;
//                    existing.StageName = model.StageName;

//                    await _context.SaveChangesAsync();
//                }
//            }
//            else
//            {
//                var maxSequence = await _context.VisaStageMasters
//                    .Where(x => x.CountryId == model.CountryId)
//                    .MaxAsync(x => (int?)x.StageSequence) ?? 0;

//                model.StageSequence = maxSequence + 1;

//                _context.VisaStageMasters.Add(model);
//                await _context.SaveChangesAsync();
//            }

//            //return RedirectToAction(nameof(Index));
//            return RedirectToAction(nameof(Index), new { tab = "visa" });
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> CreateOnboarding(OnboardingStageMaster model)
//        {
//            if (model.StageId > 0)
//            {
//                var existing = await _context.OnboardingStageMasters.FindAsync(model.StageId);

//                if (existing != null)
//                {
//                    existing.CountryId = model.CountryId;
//                    existing.CompanyId = model.CompanyId;
//                    existing.StageName = model.StageName;

//                    await _context.SaveChangesAsync();
//                }
//            }
//            else
//            {
//                var maxSequence = await _context.OnboardingStageMasters
//                    .Where(x => x.CountryId == model.CountryId)
//                    .MaxAsync(x => (int?)x.StageSequence) ?? 0;

//                model.StageSequence = maxSequence + 1;

//                _context.OnboardingStageMasters.Add(model);
//                await _context.SaveChangesAsync();
//            }
//            return RedirectToAction(nameof(Index), new { tab = "onboarding" });
//            //return RedirectToAction(nameof(Index));
//        }

//        private void LoadDropdownData()
//        {
//            ViewBag.Countries = new SelectList(_context.Countries, "Id", "Name");

//            ViewBag.CompanyList = new SelectList(_context.CompanyMasters, "CompanyId", "CompanyName");
//        }
//    }
//}


