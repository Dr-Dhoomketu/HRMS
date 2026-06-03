using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class SkillMasterController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _db;
        private readonly IDropdownService _dropdownService;
        public SkillMasterController(PermissionHelper permissionHelper, HRMSDbContext context, IDropdownService dropdownService)
        {
            _permissionHelper = permissionHelper;
            _db = context;
            _dropdownService = dropdownService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _db.Pages
                .Where(p => p.PageName == "Skill")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
            }

            // Permissions
            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);
            var canMasking = await _permissionHelper.HasPermissionAsync(pageId, 7);

            // NoAccess case
            if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            // FullAccess case
            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = canMasking = true;
            }

            var skills = canView
                ? await _db.SkillMasters.ToListAsync()
                : new List<SkillMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(skills);
        }
        public async Task<IActionResult> Upsert(int? id)
        {
            ViewBag.SkillTypes = await _dropdownService.GetLookupSelectList("LKP0029");
            if (id == null)
            {
                return View();
            }
            else
            {
                SkillMaster? skill = _db.SkillMasters.Find(id);
                return View(skill);
            }
        }
        [HttpPost]
        public async Task<IActionResult> Upsert(SkillMaster skill)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.SkillTypes = await _dropdownService.GetLookupSelectList("LKP0029");
                return View(skill);
            }
            if (skill.Id == 0)
            {
                await _db.SkillMasters.AddAsync(skill);
            }
            else
            {
                _db.SkillMasters.Update(skill);
            }
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Skill saved successfully!";
            return RedirectToAction(nameof(Index));

        }
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var skill = await _db.SkillMasters.FindAsync(id);
            if (skill != null)
            {
                _db.SkillMasters.Remove(skill);
                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = "Skill deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
