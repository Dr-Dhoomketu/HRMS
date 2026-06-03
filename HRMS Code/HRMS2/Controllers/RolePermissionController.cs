using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HRMS2.Controllers
{
    public class RolePermissionController : Controller
    {
        private readonly HRMSDbContext _context;

        public RolePermissionController(HRMSDbContext context)
        {
            _context = context;
        }

        // ✅ GET: Display page for assigning permissions
        public IActionResult Index()
        {
            var roles = _context.Roles.ToList();
            var existingPermissions = _context.RolePermission.ToList();

            var model = roles.Select(role =>
            {
                var permission = existingPermissions.FirstOrDefault(p => p.RoleID == role.RoleID);

                return new RolePermission
                {
                    RoleID = role.RoleID,
                    Role = role,
                    CanEditRoleName = permission?.CanEditRoleName ?? false,
                    CanEditRoleCode = permission?.CanEditRoleCode ?? false,
                    CanEditDescription = permission?.CanEditDescription ?? false
                };
            }).ToList();

            return View(model);
        }

        // ✅ POST: Save or update permissions
        [HttpPost]
        public IActionResult Index(List<RolePermission> permissions)
        {
            //if (permissions != null && permissions.Any())
            //{
            //    foreach (var item in permissions)
            //    {
            //        var existing = _context.RolePermission
            //            .FirstOrDefault(x => x.RoleID == item.RoleID);

            //        if (existing == null)
            //        {
            //            // Insert new record
            //            item.CreatedBy = "Admin"; // Replace with logged-in user
            //            item.CreatedDate = DateTime.Now;
            //            _context.RolePermission.Add(item);
            //        }
            //        else
            //        {
            //            // Update existing record
            //            existing.CanEditRoleName = item.CanEditRoleName;
            //            existing.CanEditRoleCode = item.CanEditRoleCode;
            //            existing.CanEditDescription = item.CanEditDescription;
            //            existing.ModifiedBy = "Admin";
            //            existing.ModifiedDate = DateTime.Now;
            //        }
            //    }

            //    _context.SaveChanges();
            //    TempData["Message"] = "Permissions saved successfully!";
            //}

            return RedirectToAction(nameof(Index));
        }
    }
}
