
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class ExpenseTypeController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly PermissionHelper _permissionHelper;

    private readonly UserAccessHelper _userAccess;

    public ExpenseTypeController(
        HRMSDbContext context,
        PermissionHelper permissionHelper,
        UserAccessHelper userAccess)
    {
        _context = context;
        _permissionHelper = permissionHelper;
        _userAccess = userAccess;  // saved
    }

    public async Task<IActionResult> List()
    {
        var pageId = await _context.Pages
            .Where(p => p.PageName == "Expense")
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

        var allowedCompanies = await _userAccess.GetAccessibleCompaniesAsync();
        var allowedLocations = await _userAccess.GetAccessibleLocationsAsync();

        var expenses = canView
            ? await _context.ExpenseTypeMasters
                .Include(e => e.Company)
                .Include(e => e.Location)
                .Where(e => allowedCompanies.Contains(e.Ref_CompanyId))
                .Where(e => allowedLocations.Contains(e.Ref_LocationId))
                .ToListAsync()
            : new List<ExpenseTypeMaster>();

        ViewBag.CanAdd = canAdd;
        ViewBag.CanEdit = canEdit;
        ViewBag.CanDelete = canDelete;
        ViewBag.CanView = canView;

        return View(expenses);
    }


    public async Task<IActionResult> Index(int? id)
    {
        var model = new ExpenseTypeViewModel();

        if (id.HasValue)
        {
            var exp = await _context.ExpenseTypeMasters.FindAsync(id.Value);
            if (exp == null) return NotFound();

            model.ExpenseId = exp.ExpenseId;
            model.CompanyId = exp.Ref_CompanyId;
            model.LocationId = exp.Ref_LocationId;
            model.ExpenseCode = exp.ExpenseCode;
            model.ExpenseName = exp.ExpenseName;
            model.Description = exp.Description;
            model.IsReimbursable = exp.IsReimbursable;
            model.IsActive = exp.IsActive;
            model.FromDate = exp.FromDate;
            model.ToDate = exp.ToDate;
        }
        else
        {
            model.ExpenseCode = GenerateExpenseCode();
            model.IsActive = true;
        }

        await LoadDropdownsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ExpenseTypeViewModel model)
    {
        // Block future ToDate
        if (model.ToDate.HasValue && model.ToDate.Value.Date > DateTime.Today)
        {
            ModelState.AddModelError("ToDate", "Future date is not allowed.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model);
            return View(model);
        }

        // FINAL ACTIVE LOGIC
        model.IsActive =
            model.FromDate.HasValue &&
            model.FromDate.Value.Date <= DateTime.Today &&
            !model.ToDate.HasValue;

        var user = await GetLoggedInUserAsync();

        if (model.ExpenseId > 0)
        {
            var exp = await _context.ExpenseTypeMasters.FindAsync(model.ExpenseId);
            if (exp == null) return NotFound();

            exp.Ref_CompanyId = model.CompanyId;
            exp.Ref_LocationId = model.LocationId;
            exp.ExpenseName = model.ExpenseName;
            exp.Description = model.Description;
            exp.IsReimbursable = model.IsReimbursable;
            exp.IsActive = model.IsActive;
            exp.FromDate = model.FromDate;
            exp.ToDate = model.ToDate;
            exp.ModifiedBy = user.Id;
            exp.ModifiedDate = DateTime.Now;
        }
        else
        {
            _context.Add(new ExpenseTypeMaster
            {
                Ref_CompanyId = model.CompanyId,
                Ref_LocationId = model.LocationId,
                ExpenseCode = model.ExpenseCode,
                ExpenseName = model.ExpenseName,
                Description = model.Description,
                IsReimbursable = model.IsReimbursable,
                IsActive = model.IsActive,
                FromDate = model.FromDate,
                ToDate = model.ToDate,
                CreatedBy = user.Id,
                CreatedDate = DateTime.Now
            });
        }

        await _context.SaveChangesAsync();
        return RedirectToAction("List");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var exp = _context.ExpenseTypeMasters.Find(id);
        if (exp == null)
            return Json(new { success = false, message = "Not found" });

        _context.Remove(exp);
        _context.SaveChanges();

        return Json(new { success = true });
    }


   

    private async Task LoadDropdownsAsync(ExpenseTypeViewModel model)
    {
        var accessibleCompanies = await _userAccess.GetAccessibleCompaniesAsync();
        var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync(model.CompanyId);

        model.Companies = await _context.CompanyMasters
            .Where(c => c.IsActive)
            .Where(c => accessibleCompanies.Contains(c.CompanyId))
            .Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName,
                Selected = c.CompanyId == model.CompanyId
            })
            .ToListAsync();

        if (model.CompanyId > 0)
        {
            model.Locations = await _context.LocationMasters
                .Where(l => l.IsActive)
                .Where(l => l.Ref_CompanyId == model.CompanyId)   // KEY FIX
                .Where(l => accessibleLocations.Contains(l.LocationId))
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = l.LocationId == model.LocationId
                })
                .ToListAsync();
        }
        else
        {
            // No company → no locations
            model.Locations = new List<SelectListItem>();
        }
    }

    public async Task<IActionResult> GetLocations(int companyId)
    {
        var accessibleLocations = await _userAccess.GetAccessibleLocationsAsync();

        var locations = await _context.LocationMasters
            .Where(l => l.IsActive)
            .Where(l => l.Ref_CompanyId == companyId)
            .Where(l => accessibleLocations.Contains(l.LocationId))
            .Select(l => new SelectListItem
            {
                Value = l.LocationId.ToString(),
                Text = l.LocationName
            })
            .ToListAsync();

        return Json(locations);
    }



    private string GenerateExpenseCode()
    {
        var last = _context.ExpenseTypeMasters
            .OrderByDescending(e => e.ExpenseId)
            .Select(e => e.ExpenseCode)
            .FirstOrDefault();

        if (string.IsNullOrEmpty(last))
            return "EXP0001";

        int num = int.Parse(last.Substring(3)) + 1;
        return $"EXP{num:D4}";
    }

    private async Task<User> GetLoggedInUserAsync()
    {
        var username = User.Identity?.Name;
        return await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
    }
}
