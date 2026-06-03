
using HRMS2.Data;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc;
using HRMS2.Models;
using Microsoft.EntityFrameworkCore;

public class ModulePermissionController : Controller
{
    private readonly HRMSDbContext _context;

    public ModulePermissionController(HRMSDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult MPermission(int? roleId)
    {
        ViewBag.Roles = new SelectList(_context.Roles, "RoleID", "RoleName", roleId);

        var modules = _context.Modules.ToList();
        var permissions = _context.Permissions.ToList();

        var assigned = new List<ModulePermission>();
        if (roleId.HasValue)
        {
            assigned = _context.ModulePermissions
                .Where(mp => mp.RoleID == roleId.Value)
                .ToList();
        }

        ViewBag.Modules = modules;
        ViewBag.Permissions = permissions;
        ViewBag.AssignedPermissions = assigned;
        ViewBag.SelectedRole = roleId;

        return View();
    }

    [HttpPost]
    public IActionResult MPermission(int RoleID, [FromForm] Dictionary<int, List<int>> Permissions)
    {
        // Get all existing permissions for this role
        var existing = _context.ModulePermissions
            .Where(x => x.RoleID == RoleID)
            .ToList();

        // Build a HashSet of selected values from the form
        var selected = new HashSet<(int ModuleID, int PermissionID)>();

        if (Permissions != null)
        {
            foreach (var moduleId in Permissions.Keys)
            {
                var permIds = Permissions[moduleId];
                if (permIds != null)
                {
                    foreach (var permId in permIds)
                    {
                        selected.Add((moduleId, permId));
                    }
                }
            }
        }

        // 1️⃣ Add missing permissions (checked but not in DB yet)
        foreach (var sel in selected)
        {
            if (!existing.Any(e => e.ModuleID == sel.ModuleID && e.PermissionID == sel.PermissionID))
            {
                _context.ModulePermissions.Add(new ModulePermission
                {
                    RoleID = RoleID,
                    ModuleID = sel.ModuleID,
                    PermissionID = sel.PermissionID,
                    CreatedDate = DateTime.Now
                });
            }
        }
        // Get moduleIds that were submitted in this form (current page only)
        var submittedModuleIds = Permissions?.Keys.ToList() ?? new List<int>();

        // Remove unchecked permissions ONLY for submitted modules
        foreach (var ex in existing)
        {
            if (submittedModuleIds.Contains(ex.ModuleID))
            {
                if (!selected.Contains((ex.ModuleID, ex.PermissionID)))
                {
                    _context.ModulePermissions.Remove(ex);
                }
            }
        }

        // 2️⃣ Remove unchecked permissions (in DB but not in form)
        //foreach (var ex in existing)
        //{
        //    if (!selected.Contains((ex.ModuleID, ex.PermissionID)))
        //    {
        //        _context.ModulePermissions.Remove(ex);
        //    }
        //}

        _context.SaveChanges();

        TempData["SuccessMessage"] = "Permissions updated successfully!";
        //return RedirectToAction("MPermission");
        //, new { roleId = RoleID });
        return RedirectToAction("SubModulePermission", "SubModulePermission", new { roleId = RoleID });

    }


    public IActionResult ModuleList()
    {
        // Load all module permissions with related Role, Module, Permission
        var list = _context.ModulePermissions
            .Include(mp => mp.Role)
            .Include(mp => mp.Module)
            .Include(mp => mp.Permission)
            .OrderBy(mp => mp.RoleID)
            .ThenBy(mp => mp.ModuleID)
            .ToList();

        return View(list);
    }

}





//using HRMS2.Data;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.AspNetCore.Mvc;
//using HRMS2.Models;
//using Microsoft.EntityFrameworkCore;

//public class ModulePermissionController : Controller
//{
//    private readonly HRMSDbContext _context;

//    public ModulePermissionController(HRMSDbContext context)
//    {
//        _context = context;
//    }

//    [HttpGet]
//    public IActionResult MPermission(int? roleId)
//    {
//        ViewBag.Roles = new SelectList(_context.Roles, "RoleID", "RoleName", roleId);

//        var modules = _context.Modules.ToList();
//        var permissions = _context.Permissions.ToList();

//        var assigned = new List<ModulePermission>();
//        if (roleId.HasValue)
//        {
//            assigned = _context.ModulePermissions
//                .Where(mp => mp.RoleID == roleId.Value)
//                .ToList();
//        }

//        ViewBag.Modules = modules;
//        ViewBag.Permissions = permissions;
//        ViewBag.AssignedPermissions = assigned;
//        ViewBag.SelectedRole = roleId;

//        return View();
//    }

//    [HttpPost]
//    public IActionResult MPermission(int RoleID, [FromForm] Dictionary<int, List<int>> Permissions)
//    {
//        // Get all existing permissions for this role
//        var existing = _context.ModulePermissions
//            .Where(x => x.RoleID == RoleID)
//            .ToList();

//        // Build a HashSet of selected values from the form
//        var selected = new HashSet<(int ModuleID, int PermissionID)>();

//        if (Permissions != null)
//        {
//            foreach (var moduleId in Permissions.Keys)
//            {
//                var permIds = Permissions[moduleId];
//                if (permIds != null)
//                {
//                    foreach (var permId in permIds)
//                    {
//                        selected.Add((moduleId, permId));
//                    }
//                }
//            }
//        }

//        // 1️⃣ Add missing permissions (checked but not in DB yet)
//        foreach (var sel in selected)
//        {
//            if (!existing.Any(e => e.ModuleID == sel.ModuleID && e.PermissionID == sel.PermissionID))
//            {
//                _context.ModulePermissions.Add(new ModulePermission
//                {
//                    RoleID = RoleID,
//                    ModuleID = sel.ModuleID,
//                    PermissionID = sel.PermissionID,
//                    CreatedDate = DateTime.Now
//                });
//            }
//        }

//        // 2️⃣ Remove unchecked permissions (in DB but not in form)
//        foreach (var ex in existing)
//        {
//            if (!selected.Contains((ex.ModuleID, ex.PermissionID)))
//            {
//                _context.ModulePermissions.Remove(ex);
//            }
//        }

//        _context.SaveChanges();

//        TempData["SuccessMessage"] = "Permissions updated successfully!";
//        //return RedirectToAction("MPermission");
//        //, new { roleId = RoleID });
//        return RedirectToAction("SubModulePermission", "SubModulePermission", new { roleId = RoleID });

//    }


//    public IActionResult ModuleList()
//    {
//        // Load all module permissions with related Role, Module, Permission
//        var list = _context.ModulePermissions
//            .Include(mp => mp.Role)
//            .Include(mp => mp.Module)
//            .Include(mp => mp.Permission)
//            .OrderBy(mp => mp.RoleID)
//            .ThenBy(mp => mp.ModuleID)
//            .ToList();

//        return View(list);
//    }

//}


