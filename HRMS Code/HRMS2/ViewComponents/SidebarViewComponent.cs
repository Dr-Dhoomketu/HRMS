

using HRMS2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.ViewComponents
{
    public class SidebarViewComponent : ViewComponent
    {
        private readonly HRMSDbContext _context;

        public SidebarViewComponent(HRMSDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                var roleClaim = HttpContext.User.FindFirst("RoleId");
                var roleId = 0;

                if (roleClaim != null)
                    roleId = Convert.ToInt32(roleClaim.Value);
                else
                    roleId = 0;

                // ⭐ DEFAULT: If Role = 2, show everything (your existing logic)
                if (roleId == 2)
                {
                    var modules1 = await _context.Modules
                        .Include(m => m.SubModules)
                            .ThenInclude(sm => sm.Pages)
                        .OrderBy(m => m.ModuleOrder)
                        .ToListAsync();

                    return View("Default", modules1);
                }

                // ⭐ Allowed pages for this Role
                var allowedPageIds = await _context.RolePagePermissions
                    .Where(rpp => rpp.RoleID == roleId)
                    .Select(rpp => rpp.PageID)
                    .Distinct()
                    .ToListAsync();

                // ⭐ NEW EXTRA CONDITION → Pages where PermissionID = 5 must be hidden
                var blockedPageIds = await _context.RolePagePermissions
     .Where(rpp => rpp.RoleID == roleId)
     .GroupBy(rpp => rpp.PageID)
     .Where(g => g.Any(x => x.PermissionID == 5)   // page has no access
              && !g.Any(x => x.PermissionID != 5)) // BUT has no other permission
     .Select(g => g.Key)
     .ToListAsync();


                // Load Modules + SubModules + Pages
                var modules = await _context.Modules
                    .Include(m => m.SubModules)
                        .ThenInclude(sm => sm.Pages)
                    .OrderBy(m => m.ModuleOrder)
                    .ToListAsync();

                // ⭐ FILTER ONLY PAGES (existing logic + new PermissionID=5 condition)
                foreach (var module in modules)
                {
                    foreach (var sub in module.SubModules)
                    {
                        sub.Pages = sub.Pages
                            .Where(p =>
                                allowedPageIds.Contains(p.PageID) &&      // existing condition
                                !blockedPageIds.Contains(p.PageID))       // NEW: hide PermissionID=5
                            .ToList();
                    }
                }

                // ⭐ Remove submodules with no visible pages (unchanged)
                foreach (var module in modules)
                {
                    module.SubModules = module.SubModules
                        .Where(sm => sm.Pages.Any())
                        .ToList();
                }

                // ⭐ Remove modules with no submodules (unchanged)
                modules = modules
                    .Where(m => m.SubModules.Any())
                    .ToList();

                return View("Default", modules);
            }
            catch
            {
                throw;
            }
        }
    }
}
