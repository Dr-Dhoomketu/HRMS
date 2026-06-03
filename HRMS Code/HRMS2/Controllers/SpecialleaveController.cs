using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class SpecialleaveController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly IWebHostEnvironment _environment;
        private readonly PermissionHelper _permissionHelper;

        public SpecialleaveController(HRMSDbContext context,
                                       IWebHostEnvironment environment,
                                       PermissionHelper permissionHelper)
        {
            _db = context;
            _environment = environment;
            _permissionHelper = permissionHelper;
        }
        private List<int> GetValidSpecialLeaveIds()
        {
            var lookup = _db.Lookups
                .FirstOrDefault(l => l.LookupCode == "LKP0020" && l.Status);

            if (lookup == null)
                return new List<int>();

            return _db.LookupDetails
                .Where(ld => ld.RefLookupId == lookup.id && ld.Status)
                .Select(ld => ld.Id)
                .ToList();
        }


        [HttpGet]
        public JsonResult GetSpecialLeaveBalance(int empCode)
        {
            var validLeaveIds = GetValidSpecialLeaveIds();

            var balances = _db.LeaveBalanceDetails
                .Where(lb => lb.EmployeeId == empCode && validLeaveIds.Contains(lb.LeaveDetailId))
                .Join(_db.LookupDetails,
                      lb => lb.LeaveDetailId,
                      ld => ld.Id,
                      (lb, ld) => new
                      {
                          leaveName = ld.DetailName,
                          leaveCount = lb.LeaveCount
                      })
                .ToList();

            return Json(balances);
        }

        public IActionResult Index()
        {
            string loggedUser = User.Identity?.Name ?? "";
            var user = _db.Users.FirstOrDefault(u => u.Username == loggedUser);
            if (user == null) return View();

            var role = _db.Roles.FirstOrDefault(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            var emp = _db.Employees
                .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.Department)
                .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.ReportingManager)
                .FirstOrDefault(e => e.EmployeeCode == user.Username || e.PersonalEmail == user.Email);
            string loggedEmpCode = emp?.EmployeeCode ?? "";
            int? loggedLocationId = emp?.EmploymentDetails.LocationId;

            List<Employee> employeesList = new();


            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employeesList = _db.Employees
                    .Where(e => e.Status == "Active")
                    .ToList();
            }
            else if (roleName == "HR")
            {
                var loc = _db.LocationMasters
                    .FirstOrDefault(l => l.LocationId == loggedLocationId);

                if (loc != null && loc.IsGlobal)
                {
                    var globalLocIds = _db.LocationMasters
                        .Where(l => l.IsGlobal)
                        .Select(l => l.LocationId)
                        .ToList();

                    employeesList = _db.Employees
                        .Where(e => globalLocIds.Contains(e.EmploymentDetails.LocationId) && e.Status == "Active")
                        .ToList();
                }
                else
                {
                    employeesList = _db.Employees
                        .Where(e => e.EmploymentDetails.LocationId == loggedLocationId && e.Status == "Active")
                        .ToList();
                }
            }
            else if (roleName == "Supervisor")
            {
                employeesList = _db.Employees
                    .Where(e =>
                        e.Status == "Active" &&
                        (
                            e.EmployeeCode == loggedEmpCode ||   // 👈 include self
                            e.EmploymentDetails.ReportingManager.EmployeeCode == loggedEmpCode        // 👈 include team
                        )
                    )
                    .ToList();
            }

            else
            {
                // Employee
                employeesList = _db.Employees
                    .Where(e => e.EmployeeCode == loggedEmpCode && e.Status == "Active")
                    .ToList();
            }



            ViewBag.Employees = employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.EmployeeCode} - {e.GetFullName()}"
                })
                .ToList();

            ViewBag.SelectedEmployee = loggedEmpCode;
            ViewBag.EmployeeCode = loggedEmpCode;
            ViewBag.EmployeeName = $"{emp?.FirstName} {emp?.LastName}";
            if (roleName == "Admin" || roleName == "Super Admin")
            {
                ViewBag.DepartmentId = null;
                ViewBag.Department = "";
            }
            else
            {
                if (emp != null)
                {
                    ViewBag.Department = emp?.EmploymentDetails?.Department?.DepartmentName ?? "";
                }
                ViewBag.DepartmentId = emp?.EmploymentDetails?.DepartmentId;
            }

            var balanceLeaveIds = _db.LeaveBalanceDetails
       .Where(lb => emp != null && lb.EmployeeId == emp.Id)
       .Select(lb => lb.LeaveDetailId)
       .Distinct()
       .ToList();



            ViewBag.LeaveTypes = GetLookupByCode("LKP0020"); // Special Leave master
            return View();
        }



        [HttpGet]
        public JsonResult GetEmployeeDetailsByCode(string empCode)
        {
            var emp = _db.Employees.FirstOrDefault(e => e.EmployeeCode == empCode);
            if (emp == null) return Json(null);

            return Json(new
            {
                fullName = emp.GetFullName(),
                department = emp?.EmploymentDetails?.Department?.DepartmentName,
                departmentId = emp.EmploymentDetails.DepartmentId
            });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromForm] LeaveApply model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Please fill all required fields.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                var emp = await _db.Employees.FirstOrDefaultAsync(x => x.Id == model.EmployeeID);
                if (emp == null)
                {
                    TempData["Error"] = "Employee not found.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                int leaveLookupId = model.LeaveTypeID;

                var policy = await _db.LeaveMasters.FirstOrDefaultAsync(x =>
                    x.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
                    x.Ref_LocationId == emp.EmploymentDetails.LocationId &&
                    x.Ref_CategoryId == emp.EmploymentDetails.EmployeeCategoryId &&
                    x.LeaveName == leaveLookupId &&
                    x.IsActive);

                if (policy == null)
                {
                    TempData["Error"] = "Leave policy not found.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                // Resolve Leave Name
                var leaveLookup = await _db.LookupDetails.FirstOrDefaultAsync(ld => ld.Id == leaveLookupId);
                string leaveNameText = leaveLookup?.DetailName?.Trim() ?? string.Empty;

                // Resolve Employee Gender
                string empGenderName = "";
                if (!string.IsNullOrWhiteSpace(emp.Gender))
                {
                    if (int.TryParse(emp.Gender, out int genderId))
                    {
                        empGenderName = await _db.LookupDetails
                            .Where(ld => ld.Id == genderId)
                            .Select(ld => ld.DetailName)
                            .FirstOrDefaultAsync() ?? "";
                    }
                    else empGenderName = emp.Gender;
                }

                bool isMaternity = leaveNameText.Contains("maternity", StringComparison.OrdinalIgnoreCase);
                bool isPaternity = leaveNameText.Contains("paternity", StringComparison.OrdinalIgnoreCase);
                bool isBereavement = leaveNameText.Contains("bereav", StringComparison.OrdinalIgnoreCase);
                bool isVacation = leaveNameText.Contains("vacation", StringComparison.OrdinalIgnoreCase);

                // Special Leave Rules
                if (isMaternity)
                {
                    if (!empGenderName.Equals("Female", StringComparison.OrdinalIgnoreCase))
                    {
                        TempData["Error"] = "Only female employees can apply for maternity leave.";
                        LoadPageForReturn(model.EmployeeID);
                        return RedirectToAction("Index");
                    }
                    if (model.Attachment == null)
                    {
                        TempData["Error"] = "Attachment is mandatory for maternity leave.";
                        LoadPageForReturn(model.EmployeeID);
                        return RedirectToAction("Index");
                    }
                }

                if (isPaternity)
                {
                    if (!empGenderName.Equals("Male", StringComparison.OrdinalIgnoreCase))
                    {
                        TempData["Error"] = "Only male employees can apply for paternity leave.";
                        LoadPageForReturn(model.EmployeeID);
                        return RedirectToAction("Index");
                    }
                    if (model.Attachment == null)
                    {
                        TempData["Error"] = "Attachment is mandatory for paternity leave.";
                        LoadPageForReturn(model.EmployeeID);
                        return RedirectToAction("Index");
                    }
                }

                if (isVacation)
                {
                    if (!emp.EmploymentDetails.DateOfJoining.HasValue || DateOnly.FromDateTime(DateTime.Now) < emp.EmploymentDetails.DateOfJoining.Value.AddYears(2))
                    {
                        TempData["Error"] = "Vacation leave is allowed only after completing 2 years of service.";
                        LoadPageForReturn(model.EmployeeID);
                        return RedirectToAction("Index");
                    }
                }

                // Same Date / Overlap
                bool existsSameDate = await _db.LeaveApply
                    .AnyAsync(x => x.EmployeeID == emp.Id &&
                                   x.ApprovalStatus != "Rejected" &&
                                   model.StartDate <= x.EndDate &&
                                   model.EndDate >= x.StartDate);

                if (existsSameDate)
                {
                    TempData["Error"] = "Leave already applied for the same date or overlapping period.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                // Clubbing Rule
                var lastLeave = await _db.LeaveApply
                    .Where(x => x.EmployeeID == emp.Id)
                    .OrderByDescending(x => x.EndDate)
                    .FirstOrDefaultAsync();

                if (lastLeave != null && policy.ClubbingOfLeaves == false && !string.IsNullOrEmpty(policy.LeaveType))
                {
                    var restrictedIds = policy.LeaveType.Split(',').Select(int.Parse).ToList();
                    if (restrictedIds.Contains(lastLeave.LeaveTypeID))
                    {
                        TempData["Error"] = "This leave cannot be clubbed with your last leave type.";
                        LoadPageForReturn(model.EmployeeID);
                        return RedirectToAction("Index");
                    }
                }

                // Duration Calculation
                double totalDays = (model.EndDate - model.StartDate).TotalDays + 1;
                model.Duration = model.DayType == "Half" ? totalDays * 0.5 : totalDays;

                if (model.DayType == "Half" && !policy.HalfDayApplicable)
                {
                    TempData["Error"] = "Half-day leave not allowed.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }

                if (policy.MaxLeavesOneTime.HasValue &&
                    (decimal)model.Duration > policy.MaxLeavesOneTime.Value)
                {
                    TempData["Error"] = $"You cannot apply more than {policy.MaxLeavesOneTime.Value} days.";
                    LoadPageForReturn(model.EmployeeID);
                    return RedirectToAction("Index");
                }
                // 🔥 FILE UPLOAD START — stores unique file name in DB
                if (model.AttachmentFile != null)
                {
                    string ext = Path.GetExtension(model.AttachmentFile.FileName);
                    string uniqueName = $"{model.EmployeeID}_{model.LeaveTypeID}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    string folder = Path.Combine(_environment.WebRootPath, "Uploads/SpecialLeaves");

                    if (!Directory.Exists(folder))
                        Directory.CreateDirectory(folder);

                    string filePath = Path.Combine(folder, uniqueName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.AttachmentFile.CopyToAsync(stream);
                    }

                    model.Attachment = uniqueName; // DB save
                }
                // ❗ SPECIAL LEAVE — NO BALANCE CHECK & NO DEDUCTION

                // Save Leave
                model.EmployeeName = $"{emp.FirstName} {emp.LastName}";
                model.ApprovalStatus = "Pending";

                _db.LeaveApply.Add(model);
                await _db.SaveChangesAsync();

                TempData["Success"] = "Special leave applied successfully!";
                return RedirectToAction("List", "LeaveApply");
            }
            catch
            {
                TempData["Error"] = "Something went wrong.";
                LoadPageForReturn(model.EmployeeID);
                return RedirectToAction("Index");
            }
        }

        private void LoadPageForReturn(int empCode)
        {
            var emp = _db.Employees.FirstOrDefault(e => e.Id == empCode);

            ViewBag.EmployeeCode = emp?.EmployeeCode;
            ViewBag.EmployeeName = $"{emp?.FirstName} {emp?.LastName}";
            ViewBag.Department = emp?.EmploymentDetails.Department.DepartmentName;
            ViewBag.DepartmentId = emp?.EmploymentDetails.DepartmentId;

            ViewBag.Employees = _db.Employees.OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.EmployeeCode} - {e.FirstName} {e.LastName}"
                })
                .ToList();

            ViewBag.LeaveTypes = GetLookupByCode("LKP0020");
            ViewBag.SelectedEmployee = empCode;
        }

        private List<SelectListItem> GetLookupByCode(string code)
        {
            var lookup = _db.Lookups.FirstOrDefault(l => l.LookupCode == code && l.Status);
            if (lookup == null) return new List<SelectListItem>();

            return _db.LookupDetails
                .Where(ld => ld.RefLookupId == lookup.id && ld.Status)
                .OrderBy(ld => ld.DetailName)
                .Select(ld => new SelectListItem
                {
                    Value = ld.Id.ToString(),
                    Text = ld.DetailName
                })
                .ToList();
        }


        // GET: Specialleave/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var leave = await _db.LeaveApply.FirstOrDefaultAsync(x => x.id == id);
            if (leave == null) return RedirectToAction("List", "LeaveApply");

            // 🔥 If file exists, convert to full file URL so view can open it
            if (!string.IsNullOrEmpty(leave.Attachment))
            {
                // If stored filename only → build full path
                if (!leave.Attachment.StartsWith("http") && !leave.Attachment.StartsWith("/"))
                {
                    leave.Attachment = "/Uploads/SpecialLeaves/" + leave.Attachment; // update folder if different
                }
            }

            LoadPageForReturn(leave.EmployeeID);
            return View(leave);
        }


        // POST: Specialleave/Edit
        [HttpPost]
        public async Task<IActionResult> Edit(LeaveApply model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Please fill all required fields.";
                    LoadPageForReturn(model.EmployeeID);
                    return View(model);
                }

                var leave = await _db.LeaveApply.FirstOrDefaultAsync(x => x.id == model.id);
                if (leave == null)
                {
                    TempData["Error"] = "Leave record not found.";
                    return RedirectToAction("List", "LeaveApply");
                }

                // --- revalidate allowed special leave rules ---
                var emp = await _db.Employees.FirstOrDefaultAsync(x => x.Id == model.EmployeeID);
                var leaveLookup = await _db.LookupDetails.FirstOrDefaultAsync(ld => ld.Id == model.LeaveTypeID);
                string leaveNameText = leaveLookup?.DetailName?.Trim() ?? "";

                string gender = emp?.Gender ?? "";
                string genderName = "";
                if (int.TryParse(gender, out int genderRef))
                    genderName = await _db.LookupDetails.Where(ld => ld.Id == genderRef).Select(ld => ld.DetailName).FirstOrDefaultAsync() ?? "";
                else genderName = gender;

                bool isMaternity = leaveNameText.Contains("maternity", StringComparison.OrdinalIgnoreCase);
                bool isPaternity = leaveNameText.Contains("paternity", StringComparison.OrdinalIgnoreCase);
                bool isVacation = leaveNameText.Contains("vacation", StringComparison.OrdinalIgnoreCase);

                if (isMaternity && !genderName.Equals("Female", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Error"] = "Only female employees can apply for maternity leave.";
                    return View(model);
                }

                if (isPaternity && !genderName.Equals("Male", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Error"] = "Only male employees can apply for paternity leave.";
                    return View(model);
                }

                if (isVacation && emp.EmploymentDetails.DateOfJoining.HasValue && DateOnly.FromDateTime(DateTime.Now) < emp.EmploymentDetails.DateOfJoining.Value.AddYears(2))
                {
                    TempData["Error"] = "Vacation leave is allowed only after completing 2 years of service.";
                    return View(model);
                }

                // ----- SAME DATE / OVERLAP CHECK -----
                bool existsSameDate = await _db.LeaveApply.AnyAsync(x =>
                    x.id != model.id &&
                    x.EmployeeID == model.EmployeeID &&
                    x.ApprovalStatus != "Rejected" &&
                    model.StartDate <= x.EndDate &&
                    model.EndDate >= x.StartDate);

                if (existsSameDate)
                {
                    TempData["Error"] = "Leave already applied for the same or overlapping dates.";
                    return View(model);
                }

                // ----- UPDATE -----
                leave.LeaveTypeID = model.LeaveTypeID;
                leave.StartDate = model.StartDate;
                leave.EndDate = model.EndDate;
                leave.DayType = model.DayType;
                leave.HalfDayType = model.HalfDayType;
                leave.Reason = model.Reason;
                leave.Duration = model.DayType == "Half"
                                ? (model.EndDate - model.StartDate).TotalDays * 0.5 + 0.5
                                : (model.EndDate - model.StartDate).TotalDays + 1;
                leave.Attachment = model.Attachment ?? leave.Attachment;
                //  leave.ModifiedDate = DateTime.Now;
                if (model.AttachmentFile != null && model.AttachmentFile.Length > 0)
                {
                    string ext = Path.GetExtension(model.AttachmentFile.FileName);
                    string uniqueName = $"{model.EmployeeID}_{model.LeaveTypeID}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    string folder = Path.Combine(_environment.WebRootPath, "Uploads/SpecialLeaves");

                    if (!Directory.Exists(folder))
                        Directory.CreateDirectory(folder);

                    string newFilePath = Path.Combine(folder, uniqueName);

                    using (var stream = new FileStream(newFilePath, FileMode.Create))
                    {
                        await model.AttachmentFile.CopyToAsync(stream);
                    }

                    // delete old file
                    if (!string.IsNullOrEmpty(leave.Attachment))
                    {
                        string oldPath = Path.Combine(folder, leave.Attachment);
                        if (System.IO.File.Exists(oldPath))
                            System.IO.File.Delete(oldPath);
                    }

                    leave.Attachment = uniqueName; // update DB
                }

                await _db.SaveChangesAsync();


                TempData["Success"] = "Special leave updated successfully!";
                return RedirectToAction("List", "LeaveApply");
            }
            catch
            {
                TempData["Error"] = "Something went wrong.";
                LoadPageForReturn(model.EmployeeID);
                return View(model);
            }
        }

    }
}
