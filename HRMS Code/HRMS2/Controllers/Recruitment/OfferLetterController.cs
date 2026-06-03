using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class OfferLetterController : Controller
{
    private readonly HRMSDbContext _context;

    public OfferLetterController(HRMSDbContext context)
    {
        _context = context;
    }

    // =========================
    // TEMPLATE LIST
    // =========================
    public async Task<IActionResult> Index()
    {
        return View(await _context.OfferLetterTemplates.ToListAsync());
    }

    // =========================
    // CREATE TEMPLATE
    // =========================
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(OfferLetterTemplate model)
    {
        _context.Add(model);
        await _context.SaveChangesAsync();
        return RedirectToAction("Index");
    }


    // =========================
    // GENERATE OFFER LETTER
    // =========================
    public async Task<IActionResult> Generate(int templateId, int candidateId)
    {
        var template = await _context.OfferLetterTemplates
                        .FirstOrDefaultAsync(x => x.Id == templateId);

        var candidate = await _context.Candidates
                        .FirstOrDefaultAsync(x => x.Id == candidateId);

        var company = await _context.CompanyMasters
                        .FirstOrDefaultAsync();   // or based on companyId

        if (template == null || candidate == null)
            return NotFound();

        string html = template.TemplateHtml;

        // Candidate
        html = html.Replace("{CandidateName}", candidate.Name ?? "");
        //html = html.Replace("{CandidateAddress}", candidate. ?? "");
        html = html.Replace("{Position}", candidate.JobTitle ?? "");
        html = html.Replace("{JoiningDate}",
            candidate.JoiningDate.ToString("dd MMM yyyy"));
        html = html.Replace("{Salary}", candidate.Salary.ToString());
        html = html.Replace("{Location}", candidate.Location ?? "");

        // Company (dynamic)
        html = html.Replace("{CompanyName}", company?.CompanyName ?? "");
        //html = html.Replace("{CompanyAddress}", company?.Address ?? "");
        //html = html.Replace("{CompanyPhone}", company?.Phone ?? "");
        html = html.Replace("{CompanyEmail}", company?.Email ?? "");

        // HR (dynamic)
        //html = html.Replace("{HRName}", company?.HRName ?? "");
        //html = html.Replace("{HRDesignation}", company?.HRDesignation ?? "");

        // Date
        html = html.Replace("{Date}", DateTime.Now.ToString("dd MMM yyyy"));

        ViewBag.OfferLetter = html;

        return View("Preview");
    }
}


//using HRMS2.Data;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//public class OfferLetterController : Controller
//{
//    private readonly HRMSDbContext _context;

//    public OfferLetterController(HRMSDbContext context)
//    {
//        _context = context;
//    }

//    // List
//    public async Task<IActionResult> Index()
//    {
//        return View(await _context.OfferLetterTemplates.ToListAsync());
//    }

//    // Create
//    public IActionResult Create()
//    {
//        return View();
//    }

//    [HttpPost]
//    public async Task<IActionResult> Create(OfferLetterTemplate model)
//    {
//        if (ModelState.IsValid)
//        {
//            _context.Add(model);
//            await _context.SaveChangesAsync();
//            return RedirectToAction("Index");
//        }

//        return View(model);
//    }

//    // Preview Template
//    public async Task<IActionResult> Preview(int id)
//    {
//        var template = await _context.OfferLetterTemplates.FindAsync(id);

//        ViewBag.Html = template.TemplateHtml;

//        return View();
//    }
//}