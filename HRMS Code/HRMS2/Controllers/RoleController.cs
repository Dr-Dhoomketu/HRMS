using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace HRMS2.Controllers
{
    public class RoleController : Controller
    {
        private readonly HRMSDbContext _context;

        public RoleController(HRMSDbContext context)
        {
            _context = context;
        }

        // ================= LIST =================
        public IActionResult UserList()
        {
            var roles = _context.Roles.ToList();
            return View(roles);
        }

        // ================= CREATE / EDIT (GET) =================
        public IActionResult UserCreate(int? id)
        {
            if (id == null)
            {
                // CREATE MODE
                var lastRole = _context.Roles
                    .OrderByDescending(r => r.RoleID)
                    .FirstOrDefault();

                int nextId = lastRole != null ? lastRole.RoleID + 1 : 1;
                ViewBag.NextRoleCode = "ROLE" + nextId.ToString("D3");

                return View(new Role());
            }
            else
            {
                // EDIT MODE
                var role = _context.Roles.Find(id);

                if (role == null)
                    return NotFound();

                return View(role);
            }
        }

        // ================= CREATE / EDIT (POST) =================
        [HttpPost]
        public IActionResult UserCreate(Role model)
        {
            if (ModelState.IsValid)
            {
                if (model.RoleID == 0)
                {
                    // CREATE
                    _context.Roles.Add(model);
                }
                else
                {
                    // EDIT
                    _context.Roles.Update(model);
                }

                _context.SaveChanges();
                return RedirectToAction("UserList");
            }

            return View(model);
        }

        // ================= DELETE =================
        [HttpPost]
        public IActionResult Delete(int id)
        {
            var role = _context.Roles.Find(id);

            if (role != null)
            {
                _context.Roles.Remove(role);
                _context.SaveChanges();
            }

            return RedirectToAction("UserList");
        }
    }
}





//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using System.Linq;

//namespace HRMS2.Controllers
//{
//    public class RoleController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public RoleController(HRMSDbContext context)
//        {
//            _context = context;
//        }
//        //[HttpGet]
//        //public IActionResult UserCreate(int? roleId)
//        //{
//        //    // Get RoleID from session if not provided
//        //    if (!roleId.HasValue)
//        //    {
//        //        roleId = HttpContext.Session.GetInt32("RoleID");
//        //    }

//        //    bool canEditRoleName = true;
//        //    bool canEditRoleCode = true;
//        //    bool canEditDescription = true;

//        //    // Check if RolePermission table has any data
//        //    bool hasPermissions = _context.RolePermission.Any();

//        //    if (roleId.HasValue && hasPermissions)
//        //    {
//        //        var permission = _context.RolePermission
//        //            .FirstOrDefault(p => p.RoleID == roleId.Value);

//        //        if (permission != null)
//        //        {
//        //            canEditRoleName = permission.CanEditRoleName;
//        //            canEditRoleCode = permission.CanEditRoleCode;
//        //            canEditDescription = permission.CanEditDescription;
//        //        }
//        //    }
//        //    else
//        //    {
//        //        // If table has no data, all fields remain enabled
//        //        canEditRoleName = false;
//        //        canEditRoleCode = false;
//        //        canEditDescription = false;
//        //    }

//        //    ViewBag.CanEditRoleName = canEditRoleName;
//        //    ViewBag.CanEditRoleCode = canEditRoleCode;
//        //    ViewBag.CanEditDescription = canEditDescription;

//        //    // ================================
//        //    // AUTO-GENERATE NEXT ROLE CODE (R-01 / R-02 / R-03 ...)
//        //    // ================================
//        //    var lastRole = _context.Roles
//        //        .OrderByDescending(r => r.RoleID)
//        //        .FirstOrDefault();

//        //    int nextNumber = 1;

//        //    if (lastRole != null && !string.IsNullOrEmpty(lastRole.RoleCode))
//        //    {
//        //        string lastCode = lastRole.RoleCode.Replace("R-", "").Trim();
//        //        int.TryParse(lastCode, out nextNumber);
//        //        nextNumber++;
//        //    }

//        //    ViewBag.NextRoleCode = "R-" + nextNumber.ToString("00");
//        //    // ================================

//        //    return View();
//        //}


//        [HttpGet]
//        public IActionResult UserCreate(int? roleId)
//        {
//            // Get RoleID from session if not provided
//            if (!roleId.HasValue)
//            {
//                roleId = HttpContext.Session.GetInt32("RoleID");
//            }

//            // Default: all textboxes enabled
//            bool canEditRoleName = true;
//            bool canEditRoleCode = true;
//            bool canEditDescription = true;

//            // Check if RolePermission table has any data
//            bool hasPermissions = _context.RolePermission.Any();

//            if (roleId.HasValue && hasPermissions)
//            {
//                var permission = _context.RolePermission
//                    .FirstOrDefault(p => p.RoleID == roleId.Value);

//                if (permission != null)
//                {
//                    // If DB value = true (1) → disable
//                    // If DB value = false (0) → enable
//                    canEditRoleName = !permission.CanEditRoleName;
//                    canEditRoleCode = !permission.CanEditRoleCode;
//                    canEditDescription = !permission.CanEditDescription;
//                }
//                else
//                {
//                    // No permission row → enable all
//                    canEditRoleName = true;
//                    canEditRoleCode = true;
//                    canEditDescription = true;
//                }
//            }
//            else
//            {
//                // No permissions in table → enable all fields
//                canEditRoleName = true;
//                canEditRoleCode = true;
//                canEditDescription = true;
//            }

//            ViewBag.CanEditRoleName = canEditRoleName;
//            ViewBag.CanEditRoleCode = canEditRoleCode;
//            ViewBag.CanEditDescription = canEditDescription;

//            // ================================
//            // AUTO-GENERATE NEXT ROLE CODE
//            // ================================
//            var lastRole = _context.Roles
//                .OrderByDescending(r => r.RoleID)
//                .FirstOrDefault();

//            int nextNumber = 1;

//            if (lastRole != null && !string.IsNullOrEmpty(lastRole.RoleCode))
//            {
//                string lastCode = lastRole.RoleCode.Replace("R-", "").Trim();
//                int.TryParse(lastCode, out nextNumber);
//                nextNumber++;
//            }

//            ViewBag.NextRoleCode = "R-" + nextNumber.ToString("00");

//            return View();
//        }


//        //[HttpGet]
//        //public IActionResult UserCreate(int? roleId)
//        //{
//        //    // Get RoleID from session if not provided
//        //    if (!roleId.HasValue)
//        //    {
//        //        roleId = HttpContext.Session.GetInt32("RoleID");
//        //    }

//        //    bool canEditRoleName = true;
//        //    bool canEditRoleCode = true;
//        //    bool canEditDescription = true;

//        //    if (roleId.HasValue)
//        //    {
//        //        var permission = _context.RolePermission
//        //            .FirstOrDefault(p => p.RoleID == roleId.Value);

//        //        if (permission != null)
//        //        {
//        //            canEditRoleName = permission.CanEditRoleName;
//        //            canEditRoleCode = permission.CanEditRoleCode;
//        //            canEditDescription = permission.CanEditDescription;
//        //        }
//        //    }
//        //    else
//        //    {
//        //        TempData["ErrorMessage"] = "RoleID not found in session.";
//        //    }

//        //    ViewBag.CanEditRoleName = canEditRoleName;
//        //    ViewBag.CanEditRoleCode = canEditRoleCode;
//        //    ViewBag.CanEditDescription = canEditDescription;

//        //    // ================================
//        //    // AUTO-GENERATE NEXT ROLE CODE (R-01 / R-02 / R-03 ...)
//        //    // ================================
//        //    var lastRole = _context.Roles
//        //        .OrderByDescending(r => r.RoleID)
//        //        .FirstOrDefault();

//        //    int nextNumber = 1;

//        //    if (lastRole != null && !string.IsNullOrEmpty(lastRole.RoleCode))
//        //    {
//        //        string lastCode = lastRole.RoleCode.Replace("R-", "").Trim();
//        //        int.TryParse(lastCode, out nextNumber);
//        //        nextNumber++;
//        //    }

//        //    ViewBag.NextRoleCode = "R-" + nextNumber.ToString("00");
//        //    // ================================

//        //    return View();
//        //}

//        // ================================
//        // POST: Create Role
//        // ================================
//        [HttpPost]
//        [ValidateAntiForgeryToken]

//        public IActionResult UserCreate(Role model)
//        {
//            try
//            {
//                if (!ModelState.IsValid)
//                {
//                    return View(model);
//                }

//                // Check duplicate role name
//                if (_context.Roles.Any(r => r.RoleName == model.RoleName))
//                {
//                    ModelState.AddModelError("RoleName", "Role already exists.");
//                    return View(model);
//                }

//                // ================================
//                // AUTO-GENERATE ROLE CODE
//                // ================================
//                var lastRole = _context.Roles
//                    .OrderByDescending(r => r.RoleID)
//                    .FirstOrDefault();

//                int nextNumber = 1;

//                if (lastRole != null && !string.IsNullOrEmpty(lastRole.RoleCode))
//                {
//                    string lastCode = lastRole.RoleCode.Replace("R-", "").Trim();
//                    int.TryParse(lastCode, out nextNumber);
//                    nextNumber++;
//                }

//                model.RoleCode = "R-" + nextNumber.ToString("00");
//                // ================================

//                _context.Roles.Add(model);
//                _context.SaveChanges();

//                TempData["SuccessMessage"] = "Role created successfully!";
//                return RedirectToAction("UserList");
//            }
//            catch (Exception)
//            {
//                ModelState.AddModelError(string.Empty, "An error occurred while creating the role.");
//                return View(model);
//            }
//        }

//        // ================================
//        // GET: List Roles
//        // ================================
//        [HttpGet]
//        public IActionResult UserList()
//        {
//            var roles = _context.Roles.ToList();
//            return View(roles);
//        }

//        // ================================
//        // GET: Get Role by ID (AJAX)
//        // ================================
//        [HttpGet]
//        public IActionResult GetRole(int id)
//        {
//            var role = _context.Roles.FirstOrDefault(r => r.RoleID == id);
//            if (role == null)
//                return NotFound();

//            return Json(role);
//        }

//        // ================================
//        // GET: Edit Role
//        // ================================
//        [HttpGet]
//        public IActionResult Edit(int id, int? roleId)
//        {
//            var role = _context.Roles.FirstOrDefault(r => r.RoleID == id);
//            if (role == null)
//                return NotFound();

//            // Get roleId from session
//            if (!roleId.HasValue)
//            {
//                roleId = HttpContext.Session.GetInt32("RoleID");
//            }

//            bool canEditRoleName = true;
//            bool canEditRoleCode = true;
//            bool canEditDescription = true;

//            if (roleId.HasValue)
//            {
//                var permission = _context.RolePermission
//                    .FirstOrDefault(p => p.RoleID == roleId.Value);

//                if (permission != null)
//                {
//                    canEditRoleName = permission.CanEditRoleName;
//                    canEditRoleCode = permission.CanEditRoleCode;
//                    canEditDescription = permission.CanEditDescription;
//                }
//            }

//            ViewBag.CanEditRoleName = canEditRoleName;
//            ViewBag.CanEditRoleCode = canEditRoleCode;
//            ViewBag.CanEditDescription = canEditDescription;

//            return View(role);
//        }

//        // ================================
//        // POST: Edit Role
//        // ================================
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public IActionResult Edit(Role role)
//        {
//            if (!ModelState.IsValid)
//            {
//                TempData["ErrorMessage"] = "Invalid input. Please check the form.";
//                return RedirectToAction("UserList");
//            }

//            var existing = _context.Roles.FirstOrDefault(r => r.RoleID == role.RoleID);
//            if (existing != null)
//            {
//                existing.RoleCode = role.RoleCode;
//                existing.RoleName = role.RoleName;
//                existing.Description = role.Description;

//                _context.SaveChanges();
//                TempData["SuccessMessage"] = "Role updated successfully!";
//            }
//            else
//            {
//                TempData["ErrorMessage"] = "Role not found!";
//            }

//            return RedirectToAction("UserList");
//        }

//        // ================================
//        // POST: Delete Role
//        // ================================
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public IActionResult Delete(int id)
//        {
//            var role = _context.Roles.FirstOrDefault(r => r.RoleID == id);
//            if (role != null)
//            {
//                _context.Roles.Remove(role);
//                _context.SaveChanges();
//                TempData["SuccessMessage"] = "Role deleted successfully!";
//            }
//            else
//            {
//                TempData["ErrorMessage"] = "Role not found!";
//            }

//            return RedirectToAction("UserList");
//        }
//    }
//}

