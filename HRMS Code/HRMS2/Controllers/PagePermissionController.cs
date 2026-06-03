using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;

public class PagePermissionController : Controller
{
    private readonly HRMSDbContext _context;

    public PagePermissionController(HRMSDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult PagePermission(int? roleId, int? moduleId, int? subModuleId)
    {
        // Load Roles
        var roles = _context.Roles
                            .Select(r => new SelectListItem
                            {
                                Value = r.RoleID.ToString(),
                                Text = r.RoleName
                            }).ToList();

        // Modules for selected Role
        var modules = new List<Module>();
        if (roleId.HasValue)
        {
            var allowedModuleIds = _context.ModulePermissions
                                           .Where(mp => mp.RoleID == roleId.Value)
                                           .Select(mp => mp.ModuleID)
                                           .Distinct()
                                           .ToList();

            modules = _context.Modules
                              .Where(m => allowedModuleIds.Contains(m.ModuleID))
                              .ToList();
        }

        // SubModules for Role + Module
        var subModules = new List<SubModule>();
        if (roleId.HasValue && moduleId.HasValue)
        {
            var allowedSubModuleIds = _context.SubModulePermissions
                                              .Where(smp => smp.RoleID == roleId.Value && smp.ModuleID == moduleId.Value)
                                              .Select(smp => smp.SubModuleID)
                                              .Distinct()
                                              .ToList();

            subModules = _context.SubModules
                                 .Where(sm => allowedSubModuleIds.Contains(sm.SubModuleID))
                                 .ToList();
        }

        // Pages for selected SubModule
        var pages = new List<Page>();
        if (subModuleId.HasValue)
        {
            pages = _context.Pages
                            .Include(p => p.SubModule)
                            .Where(p => p.SubModuleID == subModuleId.Value)
                            .ToList();
        }

        // Load all permissions
        var permissions = _context.Permissions.ToList();

        // ✅ Determine which checkboxes to auto-check
        var finalPagePermissions = new List<dynamic>();

        if (roleId.HasValue && subModuleId.HasValue)
        {
            var existingPagePerms = _context.PagePermissions
                .Where(pp => pp.RoleID == roleId.Value && pp.SubModuleID == subModuleId.Value)
                .Select(pp => new { pp.PageID, pp.PermissionID })
                .ToList();

            if (existingPagePerms.Any())
            {
                // Already saved → use PagePermissions
                finalPagePermissions = existingPagePerms
                    .Select(ep => new
                    {
                        ep.PageID,
                        ep.PermissionID,
                        IsChecked = true
                    }).ToList<dynamic>();
            }
            else
            {
                // First time → fallback to ModulePermissions
                var modulePerms = _context.ModulePermissions
                    .Where(mp => mp.RoleID == roleId.Value && mp.ModuleID == moduleId.Value)
                    .ToList();

                foreach (var pg in pages)
                {
                    foreach (var perm in permissions)
                    {
                        bool isChecked = modulePerms.Any(mp => mp.PermissionID == perm.PermissionID);
                        if (isChecked)
                        {
                            finalPagePermissions.Add(new
                            {
                                PageID = pg.PageID,
                                PermissionID = perm.PermissionID,
                                IsChecked = true
                            });
                        }
                    }
                }
            }
        }

        // Pass to View
        ViewBag.Roles = roles;
        ViewBag.Modules = modules;
        ViewBag.SubModules = subModules;
        ViewBag.Pages = pages;
        ViewBag.Permissions = permissions;
        ViewBag.FinalPagePermissions = finalPagePermissions;

        ViewBag.SelectedRole = roleId;
        ViewBag.SelectedModule = moduleId;
        ViewBag.SelectedSubModule = subModuleId;

        return View();
    }

    //[HttpPost]
    //public IActionResult SavePagePermissions(int roleId, int moduleId, int subModuleId, Dictionary<string, List<int>> Permissions)
    //{
    //    try
    //    {
    //        if (roleId == 0 || moduleId == 0 || subModuleId == 0)
    //        {
    //            TempData["ErrorMessage"] = "Please select Role, Module, and SubModule.";
    //            return RedirectToAction("PagePermission");
    //        }

    //        if (Permissions == null || !Permissions.Any())
    //        {
    //            TempData["ErrorMessage"] = "No permissions were selected!";
    //            return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
    //        }

    //        // Remove existing permissions
    //        var existing = _context.PagePermissions
    //            .Where(p => p.RoleID == roleId && p.ModuleID == moduleId && p.SubModuleID == subModuleId)
    //            .ToList();
    //        _context.PagePermissions.RemoveRange(existing);

    //        // Add new permissions only for pages that have selected permissions
    //        foreach (var kvp in Permissions.Where(k => k.Value != null && k.Value.Any()))
    //        {
    //            Guid pageId = Guid.Parse(kvp.Key); // PageID is Guid
    //            var permIds = kvp.Value;

    //            foreach (var permId in permIds)
    //            {
    //                _context.PagePermissions.Add(new PagePermission
    //                {
    //                    RoleID = roleId,
    //                    ModuleID = moduleId,
    //                    SubModuleID = subModuleId,
    //                    PageID = pageId,
    //                    PermissionID = permId,
    //                    CreatedDate = DateTime.Now
    //                });

    //                _context.RolePagePermissions.Add(new RolePagePermission
    //                {
    //                    RoleID = roleId,
    //                    ModuleID = moduleId,
    //                    SubModuleID = subModuleId,
    //                    PageID = pageId,
    //                    PermissionID = permId,
    //                    CreatedDate = DateTime.Now
    //                });
    //            }
    //        }

    //        _context.SaveChanges();
    //        TempData["SuccessMessage"] = "Page permissions saved successfully!";
    //    }
    //    catch (Exception ex)
    //    {
    //        TempData["ErrorMessage"] = $"Error saving page permissions: {ex.Message}";
    //    }

    //    return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
    //}




    [HttpPost]
    public IActionResult SavePagePermissions(int roleId, int moduleId, int subModuleId, Dictionary<string, List<int>> Permissions)
    {
        try
        {
            if (roleId == 0 || moduleId == 0 || subModuleId == 0)
            {
                TempData["ErrorMessage"] = "Please select Role, Module, and SubModule.";
                return RedirectToAction("PagePermission");
            }

            if (Permissions == null || !Permissions.Any())
            {
                TempData["ErrorMessage"] = "No permissions were selected!";
                return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
            }

            // LOOP through each PageID sent by UI
            foreach (var kvp in Permissions)
            {
                Guid pageId = Guid.Parse(kvp.Key);  // PageID
                var permIds = kvp.Value ?? new List<int>();

                // DELETE only permissions for this specific PageID
                var existing = _context.PagePermissions
                    .Where(p => p.RoleID == roleId
                             && p.ModuleID == moduleId
                             && p.SubModuleID == subModuleId
                             && p.PageID == pageId)
                    .ToList();

                _context.PagePermissions.RemoveRange(existing);

                // Also remove existing RolePagePermissions for this PageID
                var existingRolePage = _context.RolePagePermissions
                    .Where(p => p.RoleID == roleId
                             && p.ModuleID == moduleId
                             && p.SubModuleID == subModuleId
                             && p.PageID == pageId)
                    .ToList();

                _context.RolePagePermissions.RemoveRange(existingRolePage);

                // ADD new permissions for this PageID
                foreach (var permId in permIds)
                {
                    _context.PagePermissions.Add(new PagePermission
                    {
                        RoleID = roleId,
                        ModuleID = moduleId,
                        SubModuleID = subModuleId,
                        PageID = pageId,
                        PermissionID = permId,
                        CreatedDate = DateTime.Now
                    });

                    _context.RolePagePermissions.Add(new RolePagePermission
                    {
                        RoleID = roleId,
                        ModuleID = moduleId,
                        SubModuleID = subModuleId,
                        PageID = pageId,
                        PermissionID = permId,
                        CreatedDate = DateTime.Now
                    });
                }
            }

            _context.SaveChanges();

            TempData["SuccessMessage"] = "Page permissions saved successfully!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error saving page permissions: {ex.Message}";
        }

        return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
    }





    //[HttpPost]
    //public IActionResult SavePagePermissions(int roleId, int moduleId, int subModuleId, Dictionary<string, List<int>> Permissions)
    //{
    //    try
    //    {
    //        if (roleId == 0 || moduleId == 0 || subModuleId == 0)
    //        {
    //            TempData["ErrorMessage"] = "Please select Role, Module, and SubModule.";
    //            return RedirectToAction("PagePermission");
    //        }

    //        if (Permissions == null || !Permissions.Any())
    //        {
    //            TempData["ErrorMessage"] = "No permissions were selected!";
    //            return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
    //        }

    //        // Remove existing permissions
    //        var existing = _context.PagePermissions
    //            .Where(p => p.RoleID == roleId && p.ModuleID == moduleId && p.SubModuleID == subModuleId)
    //            .ToList();
    //        _context.PagePermissions.RemoveRange(existing);

    //        // Add new permissions
    //        foreach (var kvp in Permissions)
    //        {
    //            Console.WriteLine($"PageID: {kvp.Key}, PermissionIDs: {string.Join(",", kvp.Value)}");
    //            Guid pageId = Guid.Parse(kvp.Key); // PageID is Guid
    //            var permIds = kvp.Value ?? new List<int>();

    //            foreach (var permId in permIds)
    //            {
    //                _context.PagePermissions.Add(new PagePermission
    //                {
    //                    RoleID = roleId,
    //                    ModuleID = moduleId,
    //                    SubModuleID = subModuleId,
    //                    PageID = pageId,
    //                    PermissionID = permId,
    //                    CreatedDate = DateTime.Now
    //                });

    //                _context.RolePagePermissions.Add(new RolePagePermission
    //                {
    //                    RoleID = roleId,
    //                    ModuleID = moduleId,
    //                    SubModuleID = subModuleId,
    //                    PageID = pageId,
    //                    PermissionID = permId,
    //                    CreatedDate = DateTime.Now
    //                });
    //            }
    //        }

    //        _context.SaveChanges();

    //        TempData["SuccessMessage"] = "Page permissions saved successfully!";
    //    }
    //    catch (Exception ex)
    //    {
    //        TempData["ErrorMessage"] = $"Error saving page permissions: {ex.Message}";
    //    }

    //    return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
    //}

}


//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;
//using System.Linq;

//public class PagePermissionController : Controller
//{
//    private readonly HRMSDbContext _context;

//    public PagePermissionController(HRMSDbContext context)
//    {
//        _context = context;
//    }

//    [HttpGet]
//    public IActionResult PagePermission(int? roleId, int? moduleId, int? subModuleId)
//    {
//        // Load Roles
//        var roles = _context.Roles
//                            .Select(r => new SelectListItem
//                            {
//                                Value = r.RoleID.ToString(),
//                                Text = r.RoleName
//                            }).ToList();

//        // Modules for selected Role
//        var modules = new List<Module>();
//        if (roleId.HasValue)
//        {
//            var allowedModuleIds = _context.ModulePermissions
//                                           .Where(mp => mp.RoleID == roleId.Value)
//                                           .Select(mp => mp.ModuleID)
//                                           .Distinct()
//                                           .ToList();

//            modules = _context.Modules
//                              .Where(m => allowedModuleIds.Contains(m.ModuleID))
//                              .ToList();
//        }

//        // SubModules for Role + Module
//        var subModules = new List<SubModule>();
//        if (roleId.HasValue && moduleId.HasValue)
//        {
//            var allowedSubModuleIds = _context.SubModulePermissions
//                                              .Where(smp => smp.RoleID == roleId.Value && smp.ModuleID == moduleId.Value)
//                                              .Select(smp => smp.SubModuleID)
//                                              .Distinct()
//                                              .ToList();

//            subModules = _context.SubModules
//                                 .Where(sm => allowedSubModuleIds.Contains(sm.SubModuleID))
//                                 .ToList();
//        }

//        // Pages for selected SubModule
//        var pages = new List<Page>();
//        if (subModuleId.HasValue)
//        {
//            pages = _context.Pages
//                            .Include(p => p.SubModule)
//                            .Where(p => p.SubModuleID == subModuleId.Value)
//                            .ToList();
//        }

//        // Load all permissions
//        var permissions = _context.Permissions.ToList();

//        // ✅ Determine which checkboxes to auto-check
//        var finalPagePermissions = new List<dynamic>();

//        if (roleId.HasValue && subModuleId.HasValue)
//        {
//            var existingPagePerms = _context.PagePermissions
//                .Where(pp => pp.RoleID == roleId.Value && pp.SubModuleID == subModuleId.Value)
//                .Select(pp => new { pp.PageID, pp.PermissionID })
//                .ToList();

//            if (existingPagePerms.Any())
//            {
//                // Already saved → use PagePermissions
//                finalPagePermissions = existingPagePerms
//                    .Select(ep => new
//                    {
//                        ep.PageID,
//                        ep.PermissionID,
//                        IsChecked = true
//                    }).ToList<dynamic>();
//            }
//            else
//            {
//                // First time → fallback to ModulePermissions
//                var modulePerms = _context.ModulePermissions
//                    .Where(mp => mp.RoleID == roleId.Value && mp.ModuleID == moduleId.Value)
//                    .ToList();

//                foreach (var pg in pages)
//                {
//                    foreach (var perm in permissions)
//                    {
//                        bool isChecked = modulePerms.Any(mp => mp.PermissionID == perm.PermissionID);
//                        if (isChecked)
//                        {
//                            finalPagePermissions.Add(new
//                            {
//                                PageID = pg.PageID,
//                                PermissionID = perm.PermissionID,
//                                IsChecked = true
//                            });
//                        }
//                    }
//                }
//            }
//        }

//        // Pass to View
//        ViewBag.Roles = roles;
//        ViewBag.Modules = modules;
//        ViewBag.SubModules = subModules;
//        ViewBag.Pages = pages;
//        ViewBag.Permissions = permissions;
//        ViewBag.FinalPagePermissions = finalPagePermissions;

//        ViewBag.SelectedRole = roleId;
//        ViewBag.SelectedModule = moduleId;
//        ViewBag.SelectedSubModule = subModuleId;

//        return View();
//    }

//    //[HttpPost]
//    //public IActionResult SavePagePermissions(int roleId, int moduleId, int subModuleId, Dictionary<string, List<int>> Permissions)
//    //{
//    //    try
//    //    {
//    //        if (roleId == 0 || moduleId == 0 || subModuleId == 0)
//    //        {
//    //            TempData["ErrorMessage"] = "Please select Role, Module, and SubModule.";
//    //            return RedirectToAction("PagePermission");
//    //        }

//    //        if (Permissions == null || !Permissions.Any())
//    //        {
//    //            TempData["ErrorMessage"] = "No permissions were selected!";
//    //            return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
//    //        }

//    //        // Remove existing permissions
//    //        var existing = _context.PagePermissions
//    //            .Where(p => p.RoleID == roleId && p.ModuleID == moduleId && p.SubModuleID == subModuleId)
//    //            .ToList();
//    //        _context.PagePermissions.RemoveRange(existing);

//    //        // Add new permissions only for pages that have selected permissions
//    //        foreach (var kvp in Permissions.Where(k => k.Value != null && k.Value.Any()))
//    //        {
//    //            Guid pageId = Guid.Parse(kvp.Key); // PageID is Guid
//    //            var permIds = kvp.Value;

//    //            foreach (var permId in permIds)
//    //            {
//    //                _context.PagePermissions.Add(new PagePermission
//    //                {
//    //                    RoleID = roleId,
//    //                    ModuleID = moduleId,
//    //                    SubModuleID = subModuleId,
//    //                    PageID = pageId,
//    //                    PermissionID = permId,
//    //                    CreatedDate = DateTime.Now
//    //                });

//    //                _context.RolePagePermissions.Add(new RolePagePermission
//    //                {
//    //                    RoleID = roleId,
//    //                    ModuleID = moduleId,
//    //                    SubModuleID = subModuleId,
//    //                    PageID = pageId,
//    //                    PermissionID = permId,
//    //                    CreatedDate = DateTime.Now
//    //                });
//    //            }
//    //        }

//    //        _context.SaveChanges();
//    //        TempData["SuccessMessage"] = "Page permissions saved successfully!";
//    //    }
//    //    catch (Exception ex)
//    //    {
//    //        TempData["ErrorMessage"] = $"Error saving page permissions: {ex.Message}";
//    //    }

//    //    return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
//    //}




//    [HttpPost]
//    public IActionResult SavePagePermissions(int roleId, int moduleId, int subModuleId, Dictionary<string, List<int>> Permissions)
//    {
//        try
//        {
//            if (roleId == 0 || moduleId == 0 || subModuleId == 0)
//            {
//                TempData["ErrorMessage"] = "Please select Role, Module, and SubModule.";
//                return RedirectToAction("PagePermission");
//            }

//            if (Permissions == null || !Permissions.Any())
//            {
//                TempData["ErrorMessage"] = "No permissions were selected!";
//                return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
//            }

//            // LOOP through each PageID sent by UI
//            foreach (var kvp in Permissions)
//            {
//                Guid pageId = Guid.Parse(kvp.Key);  // PageID
//                var permIds = kvp.Value ?? new List<int>();

//                // DELETE only permissions for this specific PageID
//                var existing = _context.PagePermissions
//                    .Where(p => p.RoleID == roleId
//                             && p.ModuleID == moduleId
//                             && p.SubModuleID == subModuleId
//                             && p.PageID == pageId)
//                    .ToList();

//                _context.PagePermissions.RemoveRange(existing);

//                // Also remove existing RolePagePermissions for this PageID
//                var existingRolePage = _context.RolePagePermissions
//                    .Where(p => p.RoleID == roleId
//                             && p.ModuleID == moduleId
//                             && p.SubModuleID == subModuleId
//                             && p.PageID == pageId)
//                    .ToList();

//                _context.RolePagePermissions.RemoveRange(existingRolePage);

//                // ADD new permissions for this PageID
//                foreach (var permId in permIds)
//                {
//                    _context.PagePermissions.Add(new PagePermission
//                    {
//                        RoleID = roleId,
//                        ModuleID = moduleId,
//                        SubModuleID = subModuleId,
//                        PageID = pageId,
//                        PermissionID = permId,
//                        CreatedDate = DateTime.Now
//                    });

//                    _context.RolePagePermissions.Add(new RolePagePermission
//                    {
//                        RoleID = roleId,
//                        ModuleID = moduleId,
//                        SubModuleID = subModuleId,
//                        PageID = pageId,
//                        PermissionID = permId,
//                        CreatedDate = DateTime.Now
//                    });
//                }
//            }

//            _context.SaveChanges();

//            TempData["SuccessMessage"] = "Page permissions saved successfully!";
//        }
//        catch (Exception ex)
//        {
//            TempData["ErrorMessage"] = $"Error saving page permissions: {ex.Message}";
//        }

//        return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
//    }





//    //[HttpPost]
//    //public IActionResult SavePagePermissions(int roleId, int moduleId, int subModuleId, Dictionary<string, List<int>> Permissions)
//    //{
//    //    try
//    //    {
//    //        if (roleId == 0 || moduleId == 0 || subModuleId == 0)
//    //        {
//    //            TempData["ErrorMessage"] = "Please select Role, Module, and SubModule.";
//    //            return RedirectToAction("PagePermission");
//    //        }

//    //        if (Permissions == null || !Permissions.Any())
//    //        {
//    //            TempData["ErrorMessage"] = "No permissions were selected!";
//    //            return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
//    //        }

//    //        // Remove existing permissions
//    //        var existing = _context.PagePermissions
//    //            .Where(p => p.RoleID == roleId && p.ModuleID == moduleId && p.SubModuleID == subModuleId)
//    //            .ToList();
//    //        _context.PagePermissions.RemoveRange(existing);

//    //        // Add new permissions
//    //        foreach (var kvp in Permissions)
//    //        {
//    //            Console.WriteLine($"PageID: {kvp.Key}, PermissionIDs: {string.Join(",", kvp.Value)}");
//    //            Guid pageId = Guid.Parse(kvp.Key); // PageID is Guid
//    //            var permIds = kvp.Value ?? new List<int>();

//    //            foreach (var permId in permIds)
//    //            {
//    //                _context.PagePermissions.Add(new PagePermission
//    //                {
//    //                    RoleID = roleId,
//    //                    ModuleID = moduleId,
//    //                    SubModuleID = subModuleId,
//    //                    PageID = pageId,
//    //                    PermissionID = permId,
//    //                    CreatedDate = DateTime.Now
//    //                });

//    //                _context.RolePagePermissions.Add(new RolePagePermission
//    //                {
//    //                    RoleID = roleId,
//    //                    ModuleID = moduleId,
//    //                    SubModuleID = subModuleId,
//    //                    PageID = pageId,
//    //                    PermissionID = permId,
//    //                    CreatedDate = DateTime.Now
//    //                });
//    //            }
//    //        }

//    //        _context.SaveChanges();

//    //        TempData["SuccessMessage"] = "Page permissions saved successfully!";
//    //    }
//    //    catch (Exception ex)
//    //    {
//    //        TempData["ErrorMessage"] = $"Error saving page permissions: {ex.Message}";
//    //    }

//    //    return RedirectToAction("PagePermission", new { roleId, moduleId, subModuleId });
//    //}

//}


