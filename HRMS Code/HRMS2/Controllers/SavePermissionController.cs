//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;
//using System.Text.RegularExpressions;

//namespace HRMS2.Controllers
//{
//    public class SavePermissionController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public SavePermissionController(HRMSDbContext context)
//        {
//            _context = context;
//        }

//        [HttpGet]
//        public IActionResult SetPermission()
//        {
//            var model = new RolePagePermissionView
//            {
//                AllPermissions = _context.Permissions.ToList(),
//                AllPages = new List<Page>() // empty initially
//            };
//            ViewBag.Roles = new SelectList(_context.Roles.ToList(), "RoleID", "RoleName");
//            ViewBag.Modules = new SelectList(_context.Modules.ToList(), "ModuleID", "ModuleName");
//            ViewBag.SubModules = new SelectList(_context.SubModules.ToList(), "SubModuleID", "SubModuleName");
//            return View(model);
//        }

//        [HttpGet]
//        public IActionResult PermissionList()
//        {
//            var permissions = _context.RolePagePermissions
//                .Include(rp => rp.Role)
//                .Include(rp => rp.Page)
//                    .ThenInclude(p => p.SubModule)
//                        .ThenInclude(sm => sm.Module)
//                .Include(rp => rp.PermissionName) // Optional: if you have Permission navigation
//                .ToList();

//            return View(permissions);
//        }

//        [HttpGet]
//        public JsonResult GetSubModulesByModule(int moduleId)
//        {
//            var subModules = _context.SubModules
//                .Where(sm => sm.ModuleID == moduleId)
//                .Select(sm => new
//                {
//                    sm.SubModuleID,
//                    sm.SubModuleName
//                })
//                .ToList();

//            return Json(subModules);
//        }

//        //[HttpPost]
//        //public IActionResult SavePermissions(RolePagePermission model)
//        //{
//        //    var pattern = @"Permissions\[(.*?)\]-(\d+)";
//        //    bool anyPermissionAdded = false;

//        //    // Group new permissions by PageID
//        //    var newPagePermissions = new Dictionary<Guid, List<int>>();

//        //    foreach (var key in Request.Form.Keys)
//        //    {
//        //        if (key.StartsWith("Permissions["))
//        //        {
//        //            var match = Regex.Match(key, pattern);
//        //            if (match.Success)
//        //            {
//        //                var pageIdStr = match.Groups[1].Value;
//        //                var permissionIdStr = match.Groups[2].Value;

//        //                if (Guid.TryParse(pageIdStr, out Guid pageId) &&
//        //                    int.TryParse(permissionIdStr, out int permissionId))
//        //                {
//        //                    if (Request.Form[key] == "true")
//        //                    {
//        //                        if (!newPagePermissions.ContainsKey(pageId))
//        //                            newPagePermissions[pageId] = new List<int>();

//        //                        newPagePermissions[pageId].Add(permissionId);
//        //                    }
//        //                }
//        //            }
//        //        }
//        //    }

//        //    // Add only new permissions (don’t delete old ones)
//        //    foreach (var kvp in newPagePermissions)
//        //    {
//        //        var pageId = kvp.Key;
//        //        var permIds = kvp.Value;

//        //        foreach (var permId in permIds)
//        //        {
//        //            var page = _context.Pages.FirstOrDefault(p => p.PageID == pageId);
//        //            if (page != null)
//        //            {
//        //                // ✅ Check if permission already exists
//        //                bool exists = _context.RolePagePermissions.Any(rp =>
//        //                    rp.RoleID == model.RoleID &&
//        //                    rp.PageID == pageId &&
//        //                    rp.PermissionID == permId);

//        //                if (!exists) // Insert only new ones
//        //                {
//        //                    _context.RolePagePermissions.Add(new RolePagePermission
//        //                    {
//        //                        RoleID = model.RoleID,
//        //                        PageID = pageId,
//        //                        PermissionID = permId,
//        //                        SubModuleID = page.SubModuleID,
//        //                        CreatedDate = DateTime.Now
//        //                    });

//        //                    anyPermissionAdded = true;
//        //                }
//        //            }
//        //        }
//        //    }

//        //    _context.SaveChanges();

//        //    TempData["SuccessMessage"] = anyPermissionAdded
//        //        ? "Permissions saved successfully."
//        //        : "No new permissions were added.";

//        //    return RedirectToAction("SetPermission");
//        //}

//        [HttpPost]
//        public IActionResult SavePermissions(RolePagePermission model)
//        {
//            // ✅ Validate RoleID first
//            if (model.RoleID == 0)
//            {
//                TempData["ErrorMessage"] = "Please select a role before saving permissions.";
//                return RedirectToAction("SetPermission");
//            }

//            var pattern = @"Permissions\[(.*?)\]-(\d+)";
//            bool anyPermissionAdded = false;

//            // Group new permissions by PageID
//            var newPagePermissions = new Dictionary<Guid, List<int>>();

//            foreach (var key in Request.Form.Keys)
//            {
//                // Debugging: log the key names
//                Console.WriteLine($"Form Key: {key}, Value: {Request.Form[key]}");

//                if (key.StartsWith("Permissions["))
//                {
//                    var match = Regex.Match(key, pattern);
//                    if (match.Success)
//                    {
//                        var pageIdStr = match.Groups[1].Value;
//                        var permissionIdStr = match.Groups[2].Value;

//                        if (Guid.TryParse(pageIdStr, out Guid pageId) &&
//                            int.TryParse(permissionIdStr, out int permissionId))
//                        {
//                            if (Request.Form[key] == "true")
//                            {
//                                if (!newPagePermissions.ContainsKey(pageId))
//                                    newPagePermissions[pageId] = new List<int>();

//                                newPagePermissions[pageId].Add(permissionId);
//                            }
//                        }
//                    }
//                    else
//                    {
//                        Console.WriteLine($"❌ Regex did not match: {key}");
//                    }
//                }
//            }

//            // Add only new permissions (don’t delete old ones)
//            foreach (var kvp in newPagePermissions)
//            {
//                var pageId = kvp.Key;
//                var permIds = kvp.Value;

//                foreach (var permId in permIds)
//                {
//                    var page = _context.Pages.FirstOrDefault(p => p.PageID == pageId);
//                    if (page != null)
//                    {
//                        // ✅ Check if permission already exists
//                        bool exists = _context.RolePagePermissions.Any(rp =>
//                            rp.RoleID == model.RoleID &&
//                            rp.PageID == pageId &&
//                            rp.PermissionID == permId);

//                        if (!exists) // Insert only new ones
//                        {
//                            _context.RolePagePermissions.Add(new RolePagePermission
//                            {
//                                RoleID = model.RoleID,
//                                PageID = pageId,
//                                PermissionID = permId,
//                                SubModuleID = page.SubModuleID,
//                                CreatedDate = DateTime.Now
//                            });

//                            anyPermissionAdded = true;
//                        }
//                    }
//                }
//            }

//            _context.SaveChanges();

//            TempData["SuccessMessage"] = anyPermissionAdded
//                ? "Permissions saved successfully."
//                : "No new permissions were added.";

//            return RedirectToAction("SetPermission");
//        }









//        //[HttpPost]
//        //public IActionResult SavePermissions(RolePagePermission model)
//        //{
//        //    var existing = _context.RolePagePermissions
//        //        .Where(rp => rp.RoleID == model.RoleID)
//        //        .ToList();

//        //    if (existing.Any())
//        //    {
//        //        _context.RolePagePermissions.RemoveRange(existing);
//        //    }

//        //    var pattern = @"Permissions\[(.*?)\]-(\d+)";
//        //    bool anyPermissionAdded = false;

//        //    foreach (var key in Request.Form.Keys)
//        //    {
//        //        if (key.StartsWith("Permissions["))
//        //        {
//        //            var match = Regex.Match(key, pattern);
//        //            if (match.Success)
//        //            {
//        //                var pageIdStr = match.Groups[1].Value;
//        //                var permissionIdStr = match.Groups[2].Value;

//        //                if (Guid.TryParse(pageIdStr, out Guid pageId) &&
//        //                    int.TryParse(permissionIdStr, out int permissionId))
//        //                {
//        //                    if (Request.Form[key] == "true")
//        //                    {
//        //                        var page = _context.Pages.FirstOrDefault(p => p.PageID == pageId);
//        //                        if (page != null)
//        //                        {
//        //                            var permission = new RolePagePermission
//        //                            {
//        //                                RoleID = model.RoleID,
//        //                                PageID = pageId,
//        //                                PermissionID = permissionId,
//        //                                SubModuleID = page.SubModuleID,
//        //                                CreatedDate = DateTime.Now
//        //                            };

//        //                            _context.RolePagePermissions.Add(permission);
//        //                            anyPermissionAdded = true;
//        //                        }
//        //                    }
//        //                }
//        //            }
//        //        }
//        //    }

//        //    _context.SaveChanges();

//        //    TempData["SuccessMessage"] = anyPermissionAdded
//        //        ? "Permissions saved successfully."
//        //        : "No permissions were saved.";

//        //    return RedirectToAction("SetPermission");
//        //}

//        [HttpGet]
//        public JsonResult GetPagesByModule(int moduleId)
//        {
//            var pages = _context.Pages
//                .Include(p => p.SubModule)
//                .ThenInclude(sm => sm.Module)
//                .Where(p => p.SubModule.ModuleID == moduleId)
//                .Select(p => new {
//                    p.PageID,
//                    p.PageName,
//                    SubModuleName = p.SubModule.SubModuleName,
//                    ModuleName = p.SubModule.Module.ModuleName
//                })
//                .ToList();

//            return Json(pages);
//        }

//        [HttpGet]
//        public JsonResult GetPagesBySubModule(int subModuleId)
//        {
//            var pages = _context.Pages
//                .Include(p => p.SubModule)
//                .ThenInclude(sm => sm.Module)
//                .Where(p => p.SubModuleID == subModuleId)
//                .Select(p => new {
//                    p.PageID,
//                    p.PageName,
//                    SubModuleName = p.SubModule.SubModuleName,
//                    ModuleName = p.SubModule.Module.ModuleName
//                })
//                .ToList();

//            return Json(pages);
//        }
//    }
//}



using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace HRMS2.Controllers
{
    public class SavePermissionController : Controller
    {
        private readonly HRMSDbContext _context;

        public SavePermissionController(HRMSDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult SetPermission()
        {
            var model = new RolePagePermissionView
            {
                AllPermissions = _context.Permissions.ToList(),
                RolesList = new SelectList(_context.Roles.ToList(), "RoleID", "RoleName"),
                ModulesList = new SelectList(_context.Modules.ToList(), "ModuleID", "ModuleName"),
                SubModulesList = new SelectList(_context.SubModules.ToList(), "SubModuleID", "SubModuleName")
            };

            return View(model);
        }

        [HttpPost]
        public IActionResult SavePermissions(int roleId)
        {
            var pattern = @"Permissions\[(.*?)\]-(\d+)";
            var existingPermissions = _context.RolePagePermissions
                .Where(rp => rp.RoleID == roleId)
                .ToList();

            if (existingPermissions.Any())
                _context.RolePagePermissions.RemoveRange(existingPermissions);

            bool anyAdded = false;

            foreach (var key in Request.Form.Keys)
            {
                if (key.StartsWith("Permissions["))
                {
                    var match = Regex.Match(key, pattern);
                    if (match.Success)
                    {
                        var pageIdStr = match.Groups[1].Value;
                        var permissionIdStr = match.Groups[2].Value;

                        if (Guid.TryParse(pageIdStr, out Guid pageId) &&
                            int.TryParse(permissionIdStr, out int permissionId))
                        {
                            if (Request.Form[key] == "true")
                            {
                                var page = _context.Pages.FirstOrDefault(p => p.PageID == pageId);
                                if (page != null)
                                {
                                    _context.RolePagePermissions.Add(new RolePagePermission
                                    {
                                        RoleID = roleId,
                                        PageID = pageId,
                                        PermissionID = permissionId,
                                        SubModuleID = page.SubModuleID,
                                        ModuleID = page.SubModule.ModuleID,
                                        CreatedDate = DateTime.Now
                                    });
                                    anyAdded = true;
                                }
                            }
                        }
                    }
                }
            }

            _context.SaveChanges();
            TempData["SuccessMessage"] = anyAdded ? "Permissions saved successfully." : "No permissions selected.";
            return RedirectToAction("SetPermission");
        }

        [HttpGet]
        public JsonResult GetSubModulesByModule(int moduleId)
        {
            var subModules = _context.SubModules
                .Where(sm => sm.ModuleID == moduleId)
                .Select(sm => new { sm.SubModuleID, sm.SubModuleName })
                .ToList();

            return Json(subModules);
        }

        [HttpGet]
        public JsonResult GetPages(int? moduleId, int? subModuleId, int roleId)
        {
            var rolePermissions = _context.RolePagePermissions
                .Where(rp => rp.RoleID == roleId)
                .Select(rp => new { rp.PageID, rp.PermissionID })
                .ToList();

            var pagesQuery = _context.Pages
                .Include(p => p.SubModule)
                .ThenInclude(sm => sm.Module)
                .AsQueryable();

            if (moduleId.HasValue)
                pagesQuery = pagesQuery.Where(p => p.SubModule.ModuleID == moduleId.Value);

            if (subModuleId.HasValue)
                pagesQuery = pagesQuery.Where(p => p.SubModuleID == subModuleId.Value);

            var pages = pagesQuery
                .ToList()
                .Select(p => new
                {
                    p.PageID,
                    p.PageName,
                    SubModuleName = p.SubModule.SubModuleName,
                    ModuleName = p.SubModule.Module.ModuleName,
                    ExistingPermissions = rolePermissions
                        .Where(rp => rp.PageID == p.PageID)
                        .Select(rp => rp.PermissionID)
                        .ToList()
                }).ToList();

            return Json(pages);
        }
    }
}
