using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class DocumentController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly IWebHostEnvironment _env;
    private readonly PermissionHelper _permissionHelper;
    private readonly UserAccessHelper _userAccess;
    private readonly CommonExpiryService _commonExpiryService;

    public DocumentController(
        HRMSDbContext context,
        IWebHostEnvironment env,
        PermissionHelper permissionHelper,
        UserAccessHelper userAccess,
        CommonExpiryService commonExpiryService)
    {
        _context = context;
        _env = env;
        _permissionHelper = permissionHelper;
        _userAccess = userAccess;
        _commonExpiryService = commonExpiryService;
    }

 
    public async Task<IActionResult> List()
    {
        await _commonExpiryService.AutoDeactivateAsync(
            _context.DocumentMasters
                .Where(x => x.IsActive && x.ToDate != null && x.ToDate <= DateTime.Today),
            x => x.IsActive = false
        );

        var pageId = await _context.Pages
            .Where(p => p.PageName == "Document")
            .Select(p => p.PageID)
            .FirstOrDefaultAsync();

        if (pageId == Guid.Empty)
            return NotFound("Page not found.");

        var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
        var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
        var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
        var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
        var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
        var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

        if (canNoAccess)
            return RedirectToAction("AccessDenied", "Login");

        if (canFullAccess)
            canAdd = canEdit = canDelete = canView = true;

        var companies = await _userAccess.GetAccessibleCompaniesAsync();
        var locations = await _userAccess.GetAccessibleLocationsAsync();

        var documents = canView
            ? await _context.DocumentMasters
                .Include(d => d.Company)
                .Include(d => d.Location)
                .Where(d => companies.Contains(d.CompanyId))
                .Where(d => locations.Contains(d.Ref_LocationId))
                .OrderByDescending(d => d.CreatedDate)
                .ToListAsync()
            : new List<DocumentMaster>();

        ViewBag.CanAdd = canAdd;
        ViewBag.CanEdit = canEdit;
        ViewBag.CanDelete = canDelete;
        ViewBag.CanView = canView;

        return View(documents);
    }

    public async Task<IActionResult> Index(int? id)
    {
        var model = new DocumentViewModel();

        if (id.HasValue)
        {
            var doc = await _context.DocumentMasters.FindAsync(id.Value);
            if (doc == null) return NotFound();

            model.DocumentId = doc.DocumentId;
            model.DocumentCode = doc.DocumentCode;
            model.DocumentName = doc.DocumentName;
            model.DocumentType = doc.DocumentType;
            model.IsMandatory = doc.IsMandatory;
            model.IsActive = doc.ToDate.HasValue
     ? doc.ToDate.Value.Date >= DateTime.Today
     : true;

            model.FromDate = doc.FromDate;
            model.ToDate = doc.ToDate;
            model.CompanyId = doc.CompanyId;
            model.LocationId = doc.Ref_LocationId;
            model.FileName = doc.FileName;
            model.FilePath = doc.FilePath;
        }
        else
        {
            model.DocumentCode = GenerateDocumentCode();
            model.IsActive = true;
        }

        await BindDropdowns(model);
        return View(model);
    }

    // CREATE / EDIT POST 
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
    DocumentViewModel model,
    IFormFile file,
    string actionType)
    {
        
        ModelState.Remove("file");
        ModelState.Remove("actionType");
        if (model.DocumentId == 0 && (file == null || file.Length == 0))
        {
            ViewBag.FileError = "Please upload document file.";
            await BindDropdowns(model);
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            await BindDropdowns(model);
            return View(model);
        }

        model.IsActive = model.FromDate.HasValue;
        if (model.ToDate.HasValue && model.ToDate.Value.Date < DateTime.Today)
            model.IsActive = false;

        DocumentMaster document;

        if (model.DocumentId > 0)
        {
            document = await _context.DocumentMasters
                .FirstOrDefaultAsync(x => x.DocumentId == model.DocumentId);

            if (document == null) return NotFound();

            document.ModifiedBy = GetLoggedInUserId();
            document.ModifiedDate = DateTime.Now;
        }
        else
        {
            document = new DocumentMaster
            {
                DocumentCode = model.DocumentCode,
                CreatedBy = GetLoggedInUserId(),
                CreatedDate = DateTime.Now
            };
            _context.DocumentMasters.Add(document);
        }

        document.DocumentName = model.DocumentName;
        document.DocumentType = model.DocumentType;
        document.CompanyId = model.CompanyId.Value;
        document.Ref_LocationId = model.LocationId.Value;
        document.IsMandatory = model.IsMandatory;
        document.IsActive = model.IsActive;
        document.FromDate = model.FromDate;
        document.ToDate = model.ToDate;

        if (file != null && file.Length > 0)
        {
            var saved = await SaveFile(file);
            document.FileName = saved.FileName;
            document.FilePath = saved.FilePath;
        }

        await _context.SaveChangesAsync();

        if (actionType == "save_more")
            return RedirectToAction("Index");

        return RedirectToAction("List");
    }



    //private async Task BindDropdowns(DocumentViewModel model)
    //{
    //    var companies = await _userAccess.GetAccessibleCompaniesAsync();

    //    model.Companies = await _context.CompanyMasters
    //        .Where(c => c.IsActive && companies.Contains(c.CompanyId))
    //        .Select(c => new SelectListItem
    //        {
    //            Value = c.CompanyId.ToString(),
    //            Text = c.CompanyName,
    //            Selected = c.CompanyId == model.CompanyId
    //        }).ToListAsync();

    //    model.Locations = new List<SelectListItem>();

    //    if (model.CompanyId > 0)
    //    {
    //        var locations = await _userAccess.GetAccessibleLocationsAsync(model.CompanyId);

    //        model.Locations = await _context.LocationMasters
    //            .Where(l => l.IsActive && locations.Contains(l.LocationId))
    //            .Select(l => new SelectListItem
    //            {
    //                Value = l.LocationId.ToString(),
    //                Text = l.LocationName,
    //                Selected = l.LocationId == model.LocationId
    //            }).ToListAsync();
    //    }

    //}
    private async Task BindDropdowns(DocumentViewModel model)
    {
        var companies = await _userAccess.GetAccessibleCompaniesAsync();

        model.Companies = await _context.CompanyMasters
            .Where(c => c.IsActive)
            .Where(c => companies.Contains(c.CompanyId))
            .Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName,
                Selected = c.CompanyId == model.CompanyId
            })
            .ToListAsync();

        model.Locations = new List<SelectListItem>();

        if (model.CompanyId.HasValue && model.CompanyId > 0)
        {
            var allowedLocations = await _userAccess.GetAccessibleLocationsAsync(model.CompanyId.Value);

            model.Locations = await _context.LocationMasters
                .Where(l => l.IsActive)
                .Where(l => allowedLocations.Contains(l.LocationId))
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = l.LocationId == model.LocationId
                })
                .ToListAsync();
        }
    }



    public async Task<IActionResult> GetLocations(int companyId)
    {
        var locations = await _userAccess.GetAccessibleLocationsAsync(companyId);

        return Json(await _context.LocationMasters
            .Where(l => l.IsActive && locations.Contains(l.LocationId))
            .Select(l => new SelectListItem
            {
                Value = l.LocationId.ToString(),
                Text = l.LocationName
            }).ToListAsync());
    }

   

    private async Task<(string FilePath, string FileName)> SaveFile(IFormFile file)
    {
        string path = Path.Combine(_env.WebRootPath, "uploads", "documents");
        if (!Directory.Exists(path))
            Directory.CreateDirectory(path);

        string uniqueName = $"{Guid.NewGuid()}_{file.FileName}";
        string fullPath = Path.Combine(path, uniqueName);

        using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ($"/uploads/documents/{uniqueName}", file.FileName);
    }


    private string GenerateDocumentCode()
    {
        var last = _context.DocumentMasters
            .OrderByDescending(x => x.DocumentId)
            .Select(x => x.DocumentCode)
            .FirstOrDefault();

        if (string.IsNullOrEmpty(last))
            return "DOC-0001";

        int num = int.Parse(last.Replace("DOC-", "")) + 1;
        return $"DOC-{num:D4}";
    }

    [HttpGet]
    public async Task<IActionResult> PreviewDocument(int id)
    {
        var doc = await _context.DocumentMasters
            .FirstOrDefaultAsync(x => x.DocumentId == id);

        if (doc == null || string.IsNullOrEmpty(doc.FilePath))
        {
            return Json(new { success = false, message = "File not found" });
        }

        return Json(new
        {
            success = true,
            fileUrl = doc.FilePath,
            fileName = doc.FileName
        });
    }


    private int GetLoggedInUserId()
    {
        var claim = User.Claims.FirstOrDefault(c => c.Type == "UserId");
        return claim != null && int.TryParse(claim.Value, out int id) ? id : 1;
    }
}
