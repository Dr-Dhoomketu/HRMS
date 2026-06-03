using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class SubModulePermissionController : Controller
{
    private readonly HRMSDbContext _context;

    public SubModulePermissionController(HRMSDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult SubModulePermission(int? roleId, int? moduleId)
    {
        // ✅ Role dropdown
        ViewBag.Roles = new SelectList(_context.Roles.ToList(), "RoleID", "RoleName", roleId);

        // ✅ Initialize empty collections
        var modules = new List<Module>();
        var subModules = new List<SubModule>();
        var modulePermissions = new List<ModulePermission>();
        var subModulePermissions = new List<SubModulePermission>();
        var permissions = _context.Permissions.ToList();

        // ✅ Only load modules if a role is selected
        if (roleId.HasValue)
        {
            int role = roleId.Value;

            // ✅ Fetch only modules that exist in ModulePermissions for this role
            modules = (from m in _context.Modules
                       join mp in _context.ModulePermissions on m.ModuleID equals mp.ModuleID
                       where mp.RoleID == role
                       select m)
                      .Distinct()
                      .ToList();
        }

        // ✅ Load SubModules and Permissions only when both Role and Module are selected
        if (roleId.HasValue && moduleId.HasValue)
        {
            int role = roleId.Value;
            int module = moduleId.Value;

            subModules = _context.SubModules
                .Where(sm => sm.ModuleID == module)
                .Include(sm => sm.Module)
                .ToList();

            var existingSubPerms = _context.SubModulePermissions
                .Include(smp => smp.SubModule)
                .Where(smp => smp.RoleID == role && smp.SubModule.ModuleID == module)
                .ToList();

            if (existingSubPerms.Any())
            {
                subModulePermissions = existingSubPerms;
            }
            else
            {
                modulePermissions = _context.ModulePermissions
                    .Where(mp => mp.RoleID == role && mp.ModuleID == module)
                    .ToList();
            }
        }

        // ✅ Pass data to view
        ViewBag.Modules = modules; // Empty on page load, filled after selecting Role
        ViewBag.SubModules = subModules;
        ViewBag.Permissions = permissions;
        ViewBag.ModulePermissions = modulePermissions;
        ViewBag.SubModulePermissions = subModulePermissions;
        ViewBag.SelectedRole = roleId;
        ViewBag.SelectedModule = moduleId;

        return View();
    }



    [HttpPost]
    public IActionResult SaveSubModulePermissions(int RoleID, int ModuleID, Dictionary<int, List<int>> Permissions)
    {
        if (RoleID == 0 || ModuleID == 0)
        {
            TempData["ErrorMessage"] = "Role and Module are required!";
            return RedirectToAction("SubModulePermission");
        }

        if (Permissions == null || !Permissions.Any())
        {
            TempData["ErrorMessage"] = "No permissions were selected!";
            return RedirectToAction("SubModulePermission", new { roleId = RoleID, moduleId = ModuleID });
        }

        // Remove existing SubModule permissions
        var existing = _context.SubModulePermissions
            .Where(smp => smp.RoleID == RoleID && smp.SubModule.ModuleID == ModuleID)
            .ToList();
        _context.SubModulePermissions.RemoveRange(existing);

        // Add new permissions
        foreach (var kvp in Permissions)
        {
            int subModuleId = kvp.Key;
            var permIds = kvp.Value ?? new List<int>();

            foreach (var permId in permIds)
            {
                _context.SubModulePermissions.Add(new SubModulePermission
                {
                    RoleID = RoleID,
                    SubModuleID = subModuleId,
                    ModuleID = ModuleID,
                    PermissionID = permId,
                    CreatedDate = DateTime.Now
                });
            }
        }

        _context.SaveChanges();

        TempData["SuccessMessage"] = "SubModule permissions saved successfully!";
        //s return RedirectToAction("SubModulePermission", new { roleId = RoleID, moduleId = ModuleID });
        return RedirectToAction("PagePermission", "PagePermission", new { roleId = RoleID, moduleId = ModuleID }
    );
    }




}




//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;

//public class SubModulePermissionController : Controller
//{
//    private readonly HRMSDbContext _context;

//    public SubModulePermissionController(HRMSDbContext context)
//    {
//        _context = context;
//    }

//    [HttpGet]
//    public IActionResult SubModulePermission(int? roleId, int? moduleId)
//    {
//        // ✅ Role dropdown
//        ViewBag.Roles = new SelectList(_context.Roles.ToList(), "RoleID", "RoleName", roleId);

//        // ✅ Initialize empty collections
//        var modules = new List<Module>();
//        var subModules = new List<SubModule>();
//        var modulePermissions = new List<ModulePermission>();
//        var subModulePermissions = new List<SubModulePermission>();
//        var permissions = _context.Permissions.ToList();

//        // ✅ Only load modules if a role is selected
//        if (roleId.HasValue)
//        {
//            int role = roleId.Value;

//            // ✅ Fetch only modules that exist in ModulePermissions for this role
//            modules = (from m in _context.Modules
//                       join mp in _context.ModulePermissions on m.ModuleID equals mp.ModuleID
//                       where mp.RoleID == role
//                       select m)
//                      .Distinct()
//                      .ToList();
//        }

//        // ✅ Load SubModules and Permissions only when both Role and Module are selected
//        if (roleId.HasValue && moduleId.HasValue)
//        {
//            int role = roleId.Value;
//            int module = moduleId.Value;

//            subModules = _context.SubModules
//                .Where(sm => sm.ModuleID == module)
//                .Include(sm => sm.Module)
//                .ToList();

//            var existingSubPerms = _context.SubModulePermissions
//                .Include(smp => smp.SubModule)
//                .Where(smp => smp.RoleID == role && smp.SubModule.ModuleID == module)
//                .ToList();

//            if (existingSubPerms.Any())
//            {
//                subModulePermissions = existingSubPerms;
//            }
//            else
//            {
//                modulePermissions = _context.ModulePermissions
//                    .Where(mp => mp.RoleID == role && mp.ModuleID == module)
//                    .ToList();
//            }
//        }

//        // ✅ Pass data to view
//        ViewBag.Modules = modules; // Empty on page load, filled after selecting Role
//        ViewBag.SubModules = subModules;
//        ViewBag.Permissions = permissions;
//        ViewBag.ModulePermissions = modulePermissions;
//        ViewBag.SubModulePermissions = subModulePermissions;
//        ViewBag.SelectedRole = roleId;
//        ViewBag.SelectedModule = moduleId;

//        return View();
//    }



//    [HttpPost]
//    public IActionResult SaveSubModulePermissions(int RoleID, int ModuleID, Dictionary<int, List<int>> Permissions)
//    {
//        if (RoleID == 0 || ModuleID == 0)
//        {
//            TempData["ErrorMessage"] = "Role and Module are required!";
//            return RedirectToAction("SubModulePermission");
//        }

//        if (Permissions == null || !Permissions.Any())
//        {
//            TempData["ErrorMessage"] = "No permissions were selected!";
//            return RedirectToAction("SubModulePermission", new { roleId = RoleID, moduleId = ModuleID });
//        }

//        // Remove existing SubModule permissions
//        var existing = _context.SubModulePermissions
//            .Where(smp => smp.RoleID == RoleID && smp.SubModule.ModuleID == ModuleID)
//            .ToList();
//        _context.SubModulePermissions.RemoveRange(existing);

//        // Add new permissions
//        foreach (var kvp in Permissions)
//        {
//            int subModuleId = kvp.Key;
//            var permIds = kvp.Value ?? new List<int>();

//            foreach (var permId in permIds)
//            {
//                _context.SubModulePermissions.Add(new SubModulePermission
//                {
//                    RoleID = RoleID,
//                    SubModuleID = subModuleId,
//                    ModuleID = ModuleID,
//                    PermissionID = permId,
//                    CreatedDate = DateTime.Now
//                });
//            }
//        }

//        _context.SaveChanges();

//        TempData["SuccessMessage"] = "SubModule permissions saved successfully!";
//       //s return RedirectToAction("SubModulePermission", new { roleId = RoleID, moduleId = ModuleID });
//        return RedirectToAction("PagePermission","PagePermission",new { roleId = RoleID, moduleId = ModuleID }
//    );
//    }




//}

