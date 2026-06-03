using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HRMS2.Controllers
{
    public class UsersController : Controller
    {
        private readonly HRMSDbContext _context;

        public UsersController(HRMSDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Create(int? id, int? companyId, int? locationId)
        {
            var model = new User();

            if (id.HasValue)
            {
                model = _context.Users.FirstOrDefault(u => u.Id == id);
                if (model == null)
                    return NotFound();
            }


            model.RoleList = _context.Roles
             .Select(r => new SelectListItem
             {
                 Value = r.RoleID.ToString(),
                 Text = r.RoleName,
                 Selected = id.HasValue && model.RoleId == r.RoleID
             })
             .ToList();

            ViewBag.DepartmentList = _context.DepartmentMasters
                .Select(d => new SelectListItem
                {
                    Value = d.DepartmentId.ToString(),
                    Text = d.DepartmentName
                })
                .ToList();



            if (id.HasValue)
            {
                // Editing → show ONLY the assigned employee
                var emp = _context.Employees
                    .FirstOrDefault(e => e.Id == model.UserID);

                if (emp == null)
                    return NotFound();

                ViewBag.EmployeeList = new List<SelectListItem>
                {
                    new SelectListItem
                    {
                        Value = emp.Id.ToString(),
                        Text = emp.EmployeeCode + " - " + emp.GetFullName(),
                        Selected = true
                    }
                };
            }
            else
            {
                // Creating → show employees not already assigned to users
                var assignedCodes = _context.Users
                    .Select(u => u.Username)
                    .ToList();

                ViewBag.EmployeeList = _context.Employees
                    .Where(e => e.Status == "Active" && !assignedCodes.Contains(e.EmployeeCode))
                    .Select(e => new SelectListItem
                    {
                        Value = e.Id.ToString(),
                        Text = e.EmployeeCode + " - " + e.GetFullName()
                    }).ToList();
            }


            model.LocationList = _context.LocationMasters
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName,
                    Selected = id.HasValue && model.Locationid == l.LocationId
                })
                .ToList();


            model.CompanyList = _context.CompanyMasters
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName,
                    Selected = id.HasValue && model.CompanyId == c.CompanyId
                })
                .ToList();


            var corporate = _context.CorporateMasters
                .Where(c => c.IsActive)
                .OrderByDescending(c => c.CorporateId)
                .FirstOrDefault();

            if (corporate != null)
                model.CorporateCode = corporate.CorporateName;

            return View(model);
        }


        [HttpGet]
        public JsonResult GetEmployeesByCompanyLocation(int companyId, int locationId)
        {
            var employees = _context.Employees
                .Where(e => e.EmploymentDetails.CompanyId == companyId && e.EmploymentDetails.LocationId == locationId)
                .Select(e => new
                {
                    value = e.EmployeeCode,
                    text = e.FirstName + " " + e.LastName
                })
                .ToList();

            return Json(employees);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User model)
        {
            // Reload dropdowns
            model.RoleList = _context.Roles
                .Select(r => new SelectListItem { Value = r.RoleID.ToString(), Text = r.RoleName })
                .ToList();

            model.DepartmentList = _context.DepartmentMasters
                .Select(d => new SelectListItem
                {
                    Value = d.DepartmentId.ToString(),
                    Text = d.DepartmentName
                })
                .ToList();

            model.LocationList = _context.LocationMasters
                .Select(l => new SelectListItem { Value = l.LocationId.ToString(), Text = l.LocationName })
                .ToList();

            model.CompanyList = _context.CompanyMasters
                .Select(c => new SelectListItem { Value = c.CompanyId.ToString(), Text = c.CompanyName })
                .ToList();

            model.EmployeeList = _context.Employees
                .Where(e => e.Status == "Active")
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = e.EmployeeCode + " - " + e.GetFullName()
                })
                .ToList();

            if (!ModelState.IsValid)
                return View(model);


            if (model.Id == 0) // New user
            {
                var exists = await _context.Users
                    .AnyAsync(u => u.UserID == model.UserID || u.Username == model.Username);

                if (exists)
                {
                    TempData["ErrorMessage"] = "User already exists! Duplicate UserID or Username not allowed.";
                    return View(model);
                }
            }


            await CreateOrUpdateUser(model);

            TempData["SuccessMessage"] = model.Id == 0 ? "User created successfully!" : "User updated successfully!";
            return RedirectToAction(nameof(List));
        }

        private async Task CreateOrUpdateUser(User model)
        {
            // GET ROLE TEXT
            var roleItem = model.RoleList.FirstOrDefault(r => r.Value == model.RoleId.ToString());
            string roleText = roleItem?.Text ?? "";
            int roleValue = model.RoleId;

            // GET EMPLOYEE NAME
            var empItem = model.EmployeeList.FirstOrDefault(e => e.Value == model.UserID.ToString());
            string empName = empItem?.Text ?? "";

            string corpId = "CORP0001";
            Employee temp = _context.Employees.FirstOrDefault(x => x.Id == model.UserID);

            if (model.Id > 0)
            {
                var existing = await _context.Users.FirstOrDefaultAsync(u => u.Id == model.Id);

                if (existing != null)
                {
                    existing.Name = empName;
                    existing.UserID = model.UserID;
                    existing.Username = temp.EmployeeCode;
                    existing.Department = model.Department;
                    existing.RoleId = roleValue;
                    existing.RoleName = roleText;
                    existing.Email = model.Email;
                    existing.MobileNumber = model.MobileNumber;
                    existing.Password = model.Password;
                    existing.IsActive = model.IsActive;
                    existing.ModifiedBy = User.Identity?.Name;
                    existing.ModifiedDate = DateTime.Now;
                    existing.CorporateCode = corpId;
                    existing.Locationid = model.Locationid;
                    existing.CompanyId = model.CompanyId;

                    await _context.SaveChangesAsync();
                }

                return;
            }

            var duplicateUser = await _context.Users
                .AnyAsync(u => u.UserID == model.UserID || u.Username == model.Username);

            if (duplicateUser)
                throw new Exception("Duplicate user detected. Cannot create user again.");

            var newUser = new User
            {
                UserID = model.UserID,
                Username = temp.EmployeeCode,
                Password = model.Password,
                RoleId = roleValue,
                RoleName = roleText,
                Department = model.Department,
                Email = model.Email,
                MobileNumber = model.MobileNumber,
                Name = empName,
                IsActive = model.IsActive,
                CreatedBy = User.Identity?.Name,
                CreatedDate = DateTime.Now,
                CorporateCode = corpId,
                Locationid = model.Locationid,
                CompanyId = model.CompanyId
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();
        }

        public IActionResult List()
        {
            var loggedUserId = User.Identity?.Name;
            var loggedUser = _context.Users.FirstOrDefault(u => u.Username == loggedUserId);

            IQueryable<User> query = _context.Users;

            // Always load department list before returning view
            ViewBag.DepartmentList = _context.DepartmentMasters
                .AsNoTracking()
                .ToList();

            if (loggedUser == null)
            {
                return View(query.ToList());
            }

            // Admin can see all users
            if (loggedUser.RoleName == "Admin" || loggedUser.RoleName == "Super Admin")
            {
                return View(query.ToList());
            }

            // HR roles see only same company + location
            if (loggedUser.RoleName == "HR Executive" || loggedUser.RoleName == "Senior HR")
            {
                query = query.Where(u =>
                    u.CompanyId == loggedUser.CompanyId &&
                    u.Locationid == loggedUser.Locationid);
            }

            return View(query.ToList());
        }
        //public IActionResult List()
        //{
        //    var loggedUserId = User.Identity.Name;
        //    var loggedUser = _context.Users.FirstOrDefault(u => u.Username == loggedUserId);

        //    IQueryable<User> query = _context.Users;

        //    if (loggedUser == null)
        //        return View(query.ToList());

        //    if (loggedUser.RoleName == "Admin" || loggedUser.RoleName == "Super Admin")
        //        return View(query.ToList());

        //    if (loggedUser.RoleName == "HR Executive" || loggedUser.RoleName == "Senior HR")
        //    {
        //        query = query.Where(u =>
        //            u.CompanyId == loggedUser.CompanyId &&
        //            u.Locationid == loggedUser.Locationid);
        //    }
        //    ViewBag.DepartmentList = _context.DepartmentMasters.ToList();
        //    return View(query.ToList());
        //}


        public IActionResult Delete(int id)
        {
            var user = _context.Users.Find(id);
            if (user == null)
                return NotFound();

            _context.Users.Remove(user);
            _context.SaveChanges();
            TempData["SuccessMessage"] = "User deleted successfully!";
            return RedirectToAction(nameof(List));
        }

        [HttpGet]
        public JsonResult GetEmployeeDetails(int empId)
        {
            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .Where(e => e.Id == empId)
                .Select(e => new
                {
                    empId = e.Id,
                    empCode = e.EmployeeCode,
                    departmentId = e.EmploymentDetails.DepartmentId,
                    departmentName = e.EmploymentDetails.Department.DepartmentName,
                    email = e.PersonalEmail,
                    mobile = e.ContactNumber,
                    companyId = e.EmploymentDetails.CompanyId,
                    companyName = e.EmploymentDetails.Company.CompanyName,
                    locationId = e.EmploymentDetails.LocationId,
                    locationName = e.EmploymentDetails.Location.LocationName
                })
                .FirstOrDefault();

            return Json(emp);
        }

        //[HttpGet]
        //public JsonResult GetEmployeeDetails(int empId)
        //{
        //    var emp = _context.Employees
        //        .Include(e => e.EmploymentDetails)
        //        .Where(e => e.Id == empId)
        //        .Select(e => new
        //        {
        //            empId = e.Id,
        //            empCode = e.EmployeeCode,
        //            departmentId = e.EmploymentDetails != null ? e.EmploymentDetails.DepartmentId : (int?)null,
        //            email = e.PersonalEmail,
        //            mobile = e.ContactNumber,
        //            designation = e.EmploymentDetails != null ? e.EmploymentDetails.DesignationId : (int?)null,
        //            companyId = e.EmploymentDetails != null ? e.EmploymentDetails.CompanyId : (int?)null,
        //            locationId = e.EmploymentDetails != null ? e.EmploymentDetails.LocationId : (int?)null
        //        })
        //        .FirstOrDefault();

        //    return Json(emp);
        //}



    }
}



//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;
//using System;
//using System.Linq;
//using System.Threading.Tasks;

//namespace HRMS2.Controllers
//{
//    public class UsersController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public UsersController(HRMSDbContext context)
//        {
//            _context = context;
//        }

//        [HttpGet]
//        public IActionResult Create(int? id, int? companyId, int? locationId)
//        {
//            var model = new User();

//            if (id.HasValue)
//            {
//                model = _context.Users.FirstOrDefault(u => u.Id == id);
//                if (model == null)
//                    return NotFound();
//            }

//            // -------------------------
//            // ROLE DROPDOWN
//            // -------------------------
//            model.RoleList = _context.Roles
//             .Select(r => new SelectListItem
//             {
//                 Value = r.RoleID.ToString(),
//                 Text = r.RoleName,
//                 Selected = id.HasValue && model.RoleId == r.RoleID
//             })
//             .ToList();

//            ViewBag.DepartmentList = _context.DepartmentMasters
//                .Select(d => new SelectListItem
//                {
//                    Value = d.DepartmentId.ToString(),
//                    Text = d.DepartmentName
//                })
//                .ToList();


//            // ============================================================
//            // EMPLOYEE DROPDOWN FIX
//            // If EDIT -> show ONLY the assigned employee
//            // If CREATE -> show available employees except assigned ones
//            // ============================================================

//            if (id.HasValue)
//            {
//                // Editing → show ONLY the assigned employee
//                var emp = _context.Employees
//                    .FirstOrDefault(e => e.Id == model.UserID);

//                if (emp == null)
//                    return NotFound();

//                ViewBag.EmployeeList = new List<SelectListItem>
//                {
//                    new SelectListItem
//                    {
//                        Value = emp.Id.ToString(),
//                        Text = emp.EmployeeCode + " - " + emp.GetFullName(),
//                        Selected = true
//                    }
//                };
//            }
//            else
//            {
//                // Creating → show employees not already assigned to users
//                var assignedCodes = _context.Users
//                    .Select(u => u.Username)
//                    .ToList();

//                ViewBag.EmployeeList = _context.Employees
//                    .Where(e => !assignedCodes.Contains(e.EmployeeCode))
//                    .Select(e => new SelectListItem
//                    {
//                        Value = e.Id.ToString(),
//                        Text = e.EmployeeCode + " - " + e.GetFullName()
//                    }).ToList();
//            }


//            // -------------------------
//            // LOCATION DROPDOWN
//            // -------------------------
//            model.LocationList = _context.LocationMasters
//                .Select(l => new SelectListItem
//                {
//                    Value = l.LocationId.ToString(),
//                    Text = l.LocationName,
//                    Selected = id.HasValue && model.Locationid == l.LocationId
//                })
//                .ToList();

//            // -------------------------
//            // COMPANY DROPDOWN
//            // -------------------------
//            model.CompanyList = _context.CompanyMasters
//                .Select(c => new SelectListItem
//                {
//                    Value = c.CompanyId.ToString(),
//                    Text = c.CompanyName,
//                    Selected = id.HasValue && model.CompanyId == c.CompanyId
//                })
//                .ToList();

//            // -------------------------
//            // CORPORATE
//            // -------------------------
//            var corporate = _context.CorporateMasters
//                .Where(c => c.IsActive)
//                .OrderByDescending(c => c.CorporateId)
//                .FirstOrDefault();

//            if (corporate != null)
//                model.CorporateCode = corporate.CorporateName;

//            return View(model);
//        }


//        [HttpGet]
//        public JsonResult GetEmployeesByCompanyLocation(int companyId, int locationId)
//        {
//            var employees = _context.Employees
//                .Where(e => e.EmploymentDetails.CompanyId == companyId && e.EmploymentDetails.LocationId == locationId)
//                .Select(e => new
//                {
//                    value = e.EmployeeCode,
//                    text = e.FirstName + " " + e.LastName
//                })
//                .ToList();

//            return Json(employees);
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(User model)
//        {
//            // Reload dropdowns
//            model.RoleList = _context.Roles
//                .Select(r => new SelectListItem { Value = r.RoleID.ToString(), Text = r.RoleName })
//                .ToList();

//            model.DepartmentList = _context.DepartmentMasters
//                .Select(d => new SelectListItem
//                {
//                    Value = d.DepartmentId.ToString(),
//                    Text = d.DepartmentName
//                })
//                .ToList();

//            model.LocationList = _context.LocationMasters
//                .Select(l => new SelectListItem { Value = l.LocationId.ToString(), Text = l.LocationName })
//                .ToList();

//            model.CompanyList = _context.CompanyMasters
//                .Select(c => new SelectListItem { Value = c.CompanyId.ToString(), Text = c.CompanyName })
//                .ToList();

//            model.EmployeeList = _context.Employees
//                .Select(e => new SelectListItem
//                {
//                    Value = e.Id.ToString(),
//                    Text = e.EmployeeCode + " - " + e.GetFullName()
//                })
//                .ToList();

//            if (!ModelState.IsValid)
//                return View(model);

//            // -------------------------
//            // DUPLICATE USER CHECK
//            // -------------------------
//            if (model.Id == 0) // New user
//            {
//                var exists = await _context.Users
//                    .AnyAsync(u => u.UserID == model.UserID || u.Username == model.Username);

//                if (exists)
//                {
//                    TempData["ErrorMessage"] = "User already exists! Duplicate UserID or Username not allowed.";
//                    return View(model);
//                }
//            }

//            // -------------------------
//            // CREATE OR UPDATE
//            // -------------------------
//            await CreateOrUpdateUser(model);

//            TempData["SuccessMessage"] = model.Id == 0 ? "User created successfully!" : "User updated successfully!";
//            return RedirectToAction(nameof(List));
//        }

//        private async Task CreateOrUpdateUser(User model)
//        {
//            // GET ROLE TEXT
//            var roleItem = model.RoleList.FirstOrDefault(r => r.Value == model.RoleId.ToString());
//            string roleText = roleItem?.Text ?? "";
//            int roleValue = model.RoleId;

//            // GET EMPLOYEE NAME
//            var empItem = model.EmployeeList.FirstOrDefault(e => e.Value == model.UserID.ToString());
//            string empName = empItem?.Text ?? "";

//            string corpId = "CORP0001";
//            Employee temp = _context.Employees.FirstOrDefault(x => x.Id == model.UserID);
//            // ------------------------------------------------
//            // UPDATE USER
//            // ------------------------------------------------
//            if (model.Id > 0)
//            {
//                var existing = await _context.Users.FirstOrDefaultAsync(u => u.Id == model.Id);

//                if (existing != null)
//                {
//                    existing.Name = empName;
//                    existing.UserID = model.UserID;
//                    existing.Username = temp.EmployeeCode;
//                    existing.Department = model.Department;
//                    existing.RoleId = roleValue;
//                    existing.RoleName = roleText;
//                    existing.Email = model.Email;
//                    existing.MobileNumber = model.MobileNumber;
//                    existing.Password = model.Password;
//                    existing.IsActive = model.IsActive;
//                    existing.ModifiedBy = User.Identity?.Name;
//                    existing.ModifiedDate = DateTime.Now;
//                    existing.CorporateCode = corpId;
//                    existing.Locationid = model.Locationid;
//                    existing.CompanyId = model.CompanyId;

//                    await _context.SaveChangesAsync();
//                }

//                return;
//            }

//            // ------------------------------------------------
//            // CREATE NEW USER
//            // ------------------------------------------------
//            var duplicateUser = await _context.Users
//                .AnyAsync(u => u.UserID == model.UserID || u.Username == model.Username);

//            if (duplicateUser)
//                throw new Exception("Duplicate user detected. Cannot create user again.");

//            var newUser = new User
//            {
//                UserID = model.UserID,
//                Username = temp.EmployeeCode,
//                Password = model.Password,
//                RoleId = roleValue,
//                RoleName = roleText,
//                Department = model.Department,
//                Email = model.Email,
//                MobileNumber = model.MobileNumber,
//                Name = empName,
//                IsActive = model.IsActive,
//                CreatedBy = User.Identity?.Name,
//                CreatedDate = DateTime.Now,
//                CorporateCode = corpId,
//                Locationid = model.Locationid,
//                CompanyId = model.CompanyId
//            };

//            _context.Users.Add(newUser);
//            await _context.SaveChangesAsync();
//        }

//        public IActionResult List()
//        {
//            var loggedUserId = User.Identity.Name;
//            var loggedUser = _context.Users.FirstOrDefault(u => u.Username == loggedUserId);

//            IQueryable<User> query = _context.Users;

//            if (loggedUser == null)
//                return View(query.ToList());

//            if (loggedUser.RoleName == "Admin")
//                return View(query.ToList());

//            if (loggedUser.RoleName == "HR Executive" || loggedUser.RoleName == "Senior HR")
//            {
//                query = query.Where(u =>
//                    u.CompanyId == loggedUser.CompanyId &&
//                    u.Locationid == loggedUser.Locationid);
//            }
//            ViewBag.DepartmentList = _context.DepartmentMasters.ToList();
//            return View(query.ToList());
//        }

//        // ================================================
//        // Delete
//        // ================================================
//        public IActionResult Delete(int id)
//        {
//            var user = _context.Users.Find(id);
//            if (user == null)
//                return NotFound();

//            _context.Users.Remove(user);
//            _context.SaveChanges();
//            TempData["SuccessMessage"] = "User deleted successfully!";
//            return RedirectToAction(nameof(List));
//        }

//        [HttpGet]
//        public JsonResult GetEmployeeDetails(int empId)
//        {
//            var emp = _context.Employees
//                .Include(e => e.EmploymentDetails)
//                .Where(e => e.Id == empId)
//                .Select(e => new
//                {
//                    empId = e.Id,
//                    empCode = e.EmployeeCode,
//                    departmentId = e.EmploymentDetails != null ? e.EmploymentDetails.DepartmentId : (int?)null,
//                    email = e.PersonalEmail,
//                    mobile = e.ContactNumber,
//                    designation = e.EmploymentDetails != null ? e.EmploymentDetails.DesignationId : (int?)null,
//                    companyId = e.EmploymentDetails != null ? e.EmploymentDetails.CompanyId : (int?)null,
//                    locationId = e.EmploymentDetails != null ? e.EmploymentDetails.LocationId : (int?)null
//                })
//                .FirstOrDefault();

//            return Json(emp);
//        }

//        //[HttpGet]
//        //public JsonResult GetEmployeeDetails(string empCode)
//        //{
//        //    var emp = _context.Employees
//        //        .Include(e => e.EmploymentDetails)
//        //            .ThenInclude(d => d.Department)
//        //        .Include(e => e.EmploymentDetails.Company)
//        //        .Include(e => e.EmploymentDetails.Location)
//        //        .Where(e => e.EmployeeCode == empCode)
//        //        .Select(e => new
//        //        {
//        //            empCode = e.EmployeeCode,
//        //            departmentId = e.EmploymentDetails.DepartmentId,
//        //            email = e.PersonalEmail,
//        //            mobile = e.ContactNumber,
//        //            designation = e.EmploymentDetails.DesignationId,
//        //            companyId = e.EmploymentDetails.CompanyId,
//        //            locationId = e.EmploymentDetails.LocationId
//        //        })
//        //        .FirstOrDefault();

//        //    return Json(emp);
//        //}

//    }
//}