using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

public class LookupDetailController : Controller
{
  
        private readonly HRMSDbContext _context;
        private readonly PermissionHelper _permissionHelper;

        public LookupDetailController(HRMSDbContext context, PermissionHelper permissionHelper)
        {
            _context = context;
            _permissionHelper = permissionHelper;
        }

        
        public async Task<IActionResult> List()
        {
            
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Add Lookup") 
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
            }

            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);  
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2); 
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);   
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);  
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5); 
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6); 

            
            if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = true;
            }

               var lookupDetails = canView
                ? await _context.LookupDetails
                 .Include(ld => ld.Lookup) 
              .OrderBy(ld => ld.DetailName)
                    .ToListAsync()
                  : new List<LookupDetail>();


        ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;

            return View(lookupDetails);
        }
    

[HttpGet]
    public IActionResult Index()
    {
        BindLookups();

        var model = new LookupDetail
        {
            Status = true,
            DetailCode = GenerateDetailCode() 
        };

        return View(model);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(LookupDetail model, string action)
    {
        if (ModelState.IsValid)
        {
            var loggedInUsername = User.Identity?.Name;
            var loggedInUser = _context.Users.FirstOrDefault(u => u.Username == loggedInUsername);

            if (loggedInUser == null)
            {
                TempData["ErrorMessage"] = "User not found. Please log in again.";
                return RedirectToAction("Login", "Account");
            }

            model.EntryBy = loggedInUser.RoleId.ToString();
            model.EntryDate = DateTime.Now;

            _context.LookupDetails.Add(model);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Lookup Detail created successfully!";

            if (action == "save_addmore")
            {
                // Stay on same page for new entry
                ModelState.Clear();
                return RedirectToAction("Index"); // stays on the same Create page
            }
            else
            {
                // Go to list page
                return RedirectToAction("List");
            }
        }

        // Rebind dropdown if model invalid
        BindLookups();
        return View(model);
    }

    //[HttpPost]
    //[ValidateAntiForgeryToken]
    //public IActionResult Index(LookupDetail model)
    //{
    //    if (ModelState.IsValid)
    //    {
    //        var loggedInUsername = User.Identity?.Name;
    //        var loggedInUser = _context.Users.FirstOrDefault(u => u.Username == loggedInUsername);

    //        if (loggedInUser == null)
    //        {
    //            TempData["ErrorMessage"] = "User not found. Please log in again.";
    //            return RedirectToAction("Login", "Account");
    //        }

    //        model.EntryBy = loggedInUser.RoleId.ToString();
    //        model.EntryDate = DateTime.Now;

    //        _context.LookupDetails.Add(model);
    //        _context.SaveChanges();

    //        TempData["SuccessMessage"] = "Lookup Detail created successfully!";
    //        return RedirectToAction("List");
    //    }

    //    // Rebind dropdown 
    //    BindLookups();
    //    return View(model);
    //}


    [HttpGet]
    public IActionResult Edit(int id)
    {
        var lookupDetail = _context.LookupDetails.FirstOrDefault(ld => ld.Id == id);
        if (lookupDetail == null)
            return NotFound();

        BindLookups();
        return View(lookupDetail);
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(LookupDetail model)
    {
        if (ModelState.IsValid)
        {
            var existing = _context.LookupDetails.FirstOrDefault(ld => ld.Id == model.Id);
            if (existing == null)
                return NotFound();

            var loggedInUsername = User.Identity?.Name;
            var loggedInUser = _context.Users.FirstOrDefault(u => u.Username == loggedInUsername);
            if (loggedInUser == null)
            {
                TempData["ErrorMessage"] = "User not found. Please log in again.";
                return RedirectToAction("Login", "Account");
            }

            
            existing.RefLookupId = model.RefLookupId;
            existing.DetailCode = model.DetailCode;
            existing.DetailName = model.DetailName;
            existing.DetailValue = model.DetailValue;
            existing.DetailDesc = model.DetailDesc;
            existing.Status = model.Status;
            existing.ModifiedBy = loggedInUser.RoleId.ToString();
            existing.ModifiedDate = DateTime.Now;

            _context.LookupDetails.Update(existing);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Lookup Detail updated successfully!";
            return RedirectToAction("List");
        }

        BindLookups();
        return View(model);
    }

    
    [HttpPost]
    public IActionResult Delete(int id)
    {
        var lookupDetail = _context.LookupDetails.FirstOrDefault(ld => ld.Id == id);
        if (lookupDetail == null)
            return Json(new { success = false, message = "Lookup Detail not found" });

        _context.LookupDetails.Remove(lookupDetail);
        _context.SaveChanges();

        return Json(new { success = true, message = "Lookup Detail deleted successfully!" });
    }

   
    private void BindLookups()
    {
        var lookups = _context.Lookups?
            .Where(l => l.Status == true)
            .Select(l => new SelectListItem
            {
                Value = l.id.ToString(),
                Text = l.LookupName
            })
            .ToList() ?? new List<SelectListItem>();

        ViewBag.Lookups = lookups;
    }

    // Auto-generate DetailCode like "DET0001", "DET0002", etc.
    private string GenerateDetailCode()
    {
        var lastDetail = _context.LookupDetails
            .OrderByDescending(ld => ld.Id)
            .FirstOrDefault();

        int nextNumber = 1;
        if (lastDetail != null && !string.IsNullOrEmpty(lastDetail.DetailCode))
        {
            string numericPart = lastDetail.DetailCode.Substring(3); 
            if (int.TryParse(numericPart, out int num))
                nextNumber = num + 1;
        }

        return $"DET{nextNumber:D4}";
    }
}
