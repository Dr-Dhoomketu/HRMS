using DocumentFormat.OpenXml.Drawing.Charts;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace HRMS2.Controllers
{
    public class KRAController : Controller
    {
        private readonly HRMSDbContext _context;

        public KRAController(HRMSDbContext context)
        {
            _context = context;
        }
        //    public IActionResult List()
        //    {
        //        string loggedUser = User.Identity?.Name ?? "";

        //        var user = _context.Users.FirstOrDefault(u => u.Username == loggedUser);
        //        if (user == null) return Unauthorized();

        //        string role = user.RoleName?.ToLower() ?? "";

        //        var emp = _context.Employees
        //            .Include(e => e.EmploymentDetails)
        //            .ThenInclude(ed => ed.Designation)
        //            .FirstOrDefault(e => e.EmployeeCode == loggedUser);

        //        // 🔥 BASE QUERY
        //        var query = from k in _context.KRAEntries
        //                    join h in _context.KRAHeaders on k.KRAHeaderId equals h.Id
        //                    join e in _context.Employees on h.EmployeeId equals e.Id
        //                    select new { k, h, e };
        //        var approverRoles = _context.ApprovalConfigurations
        //.Where(c => c.ApprovalTypeId == 125 && c.IsActive)
        //.AsEnumerable()
        //.SelectMany(c =>
        //{
        //    if (string.IsNullOrEmpty(c.ApproverT1Json))
        //        return new List<int>();

        //    var parsed = System.Text.Json.JsonSerializer
        //        .Deserialize<List<ApproverRoleLevel>>(c.ApproverT1Json);

        //    return parsed.Select(p => p.RoleID);
        //})
        //.Distinct()
        //.ToList();
        //        // 🔥 FILTER
        //        if (role != "admin" && role != "super admin")
        //        {
        //            if (emp == null) return Unauthorized();

        //            var reportingEmpIds = _context.Employees
        //                .Where(e => e.EmploymentDetails.ReportingManagerId == user.UserID)
        //                .Select(e => e.Id)
        //                .ToList();

        //            query = query.Where(x =>
        //                x.h.EmployeeId == emp.Id ||
        //                reportingEmpIds.Contains(x.h.EmployeeId)
        //            );
        //        }

        //        bool CheckApproval(int companyId, int locationId, int categoryId)
        //        {
        //            var configs = _context.ApprovalConfigurations
        //                .Where(c =>
        //                    c.CompanyId == companyId &&
        //                    c.LocationId == locationId &&
        //                    c.EmployeeCategoryT1 == categoryId &&
        //                    c.ApprovalTypeId == 125 &&
        //                    c.IsActive
        //                )
        //                .ToList();

        //            if (!configs.Any())
        //            {
        //                Console.WriteLine("❌ No config found");
        //                return false;
        //            }

        //            foreach (var config in configs)
        //            {
        //                if (string.IsNullOrEmpty(config.ApproverT1Json))
        //                    continue;

        //                var parsed = System.Text.Json.JsonSerializer
        //                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

        //                if (parsed == null) continue;

        //                foreach (var r in parsed)
        //                {
        //                    Console.WriteLine($"DB Role: {r.RoleID} | User Role: {user.RoleId}");
        //                }

        //                if (parsed.Any(a => a.RoleID == user.RoleId))
        //                {
        //                    Console.WriteLine("✅ Role matched");
        //                    return true;
        //                }
        //            }

        //            Console.WriteLine("❌ Role NOT matched");
        //            return false;
        //        }
        //        // 🔥 FINAL DATA
        //        var data = query
        //            .AsEnumerable()
        //            .GroupBy(x => new
        //            {
        //                x.e.Id,
        //                Name = x.e.GetFullName(),
        //                x.e.EmployeeCode,
        //                Designation = x.e.EmploymentDetails?.Designation?.DesignationName ?? "-",
        //                x.h.PeriodId,
        //                x.h.Quarter,
        //                x.h.ApprovalStatus,
        //                x.h.Remarks,

        //                EndDate = _context.KRAPeriod
        //                    .Where(p => p.Id == x.h.PeriodId)
        //                    .Select(p => p.KRAEndDate)
        //                    .FirstOrDefault(),

        //                ReportingManagerId = x.e.EmploymentDetails?.ReportingManagerId,
        //                CompanyId = x.e.EmploymentDetails?.CompanyId ?? 0,
        //                LocationId = x.e.EmploymentDetails?.LocationId ?? 0,
        //                CategoryId = x.e.EmploymentDetails?.EmployeeCategoryId ?? 0
        //            })
        //            .Select(g => new KRAListVM
        //            {
        //                EmployeeId = g.Key.Id,
        //                EmployeeName = g.Key.Name,
        //                EmployeeCode = g.Key.EmployeeCode,
        //                Designation = g.Key.Designation,
        //                PeriodId = g.Key.PeriodId,
        //                Quarter = g.Key.Quarter,

        //                ApprovalStatus = g.Key.ApprovalStatus,
        //                Remarks = g.Key.Remarks,

        //                KRAId = g.Select(x => x.k.Id).FirstOrDefault(),

        //                IsKRAEnded = DateTime.Now > g.Key.EndDate,

        //                CanEdit = g.Key.ApprovalStatus == "Pending" || g.Key.ApprovalStatus == "SendBack",
        //                CanApprove =
        //g.Key.CategoryId > 0 &&
        //(
        //    role.Contains("admin") ||
        //    (
        //        (g.Key.ApprovalStatus ?? "").Trim().ToLower() == "pending" &&
        //        CheckApproval(g.Key.CompanyId, g.Key.LocationId, g.Key.CategoryId)
        //    )
        //),
        //                // ❗ KEEP OLD LOGIC (NO CHANGE)
        //                CanFillIDP =
        //g.Key.ReportingManagerId == user.UserID ||
        //role.Contains("admin") ||
        //approverRoles.Contains(user.RoleId),

        //                // ❗ KEEP OLD LOGIC (NO CHANGE)
        //                CanViewBehavioral =
        //DateTime.Now > g.Key.EndDate &&
        //(
        //    g.Key.Id == emp?.Id ||
        //    g.Key.ReportingManagerId == user.UserID ||
        //    role.Contains("admin") ||
        //    approverRoles.Contains(user.RoleId)
        //)
        //            })
        //            .ToList();

        //        return View(data);
        //    }
        public IActionResult List()
        {
            string loggedUser = User.Identity?.Name ?? "";

            var user = _context.Users.FirstOrDefault(u => u.Username == loggedUser);
            if (user == null) return Unauthorized();

            string role = user.RoleName?.ToLower() ?? "";

            //  Get logged-in employee (for normal users)
            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.Designation)
                .FirstOrDefault(e => e.EmployeeCode == loggedUser);

            // 🔥 BASE QUERY
            var query = from k in _context.KRAEntries
                        join h in _context.KRAHeaders on k.KRAHeaderId equals h.Id
                        join e in _context.Employees on h.EmployeeId equals e.Id
                        select new { k, h, e };

            //  FILTER (IMPORTANT)
            if (role != "admin" && role != "super admin")
            {
                if (emp == null) return Unauthorized();

                var reportingEmpIds = _context.Employees
                    .Where(e => e.EmploymentDetails.ReportingManagerId == user.UserID)
                    .Select(e => e.Id)
                    .ToList();

                query = query.Where(x =>
                    x.h.EmployeeId == emp.Id ||
                    reportingEmpIds.Contains(x.h.EmployeeId)
                );
            }

            var approvalConfig = _context.ApprovalConfigurations
    .FirstOrDefault(c => c.ApprovalTypeId == 125 && c.IsActive);

            var approverRoles = new List<int>();

            if (approvalConfig != null && !string.IsNullOrEmpty(approvalConfig.ApproverT1Json))
            {
                var parsed = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(approvalConfig.ApproverT1Json);

                approverRoles = parsed.Select(x => x.RoleID).ToList();
            }
            var data = query
      .AsEnumerable()
      .GroupBy(x => new
      {
          x.e.Id,
          Name = x.e.GetFullName(),
          x.e.EmployeeCode,
          Designation = x.e.EmploymentDetails?.Designation?.DesignationName ?? "-",
          x.h.PeriodId,
          x.h.Quarter,
          x.h.ApprovalStatus,
          x.h.Remarks,

          EndDate = _context.KRAPeriod
              .Where(p => p.Id == x.h.PeriodId)
              .Select(p => p.KRAEndDate)
              .FirstOrDefault(),

          ReportingManagerId = x.e.EmploymentDetails?.ReportingManagerId,
          CompanyId = x.e.EmploymentDetails?.CompanyId ?? 0,
          LocationId = x.e.EmploymentDetails?.LocationId ?? 0,
          CategoryId = x.e.EmploymentDetails?.EmployeeCategoryId ?? 0
      })
           .Select(g => new KRAListVM
           {
               EmployeeId = g.Key.Id,
               EmployeeName = g.Key.Name,
               EmployeeCode = g.Key.EmployeeCode,
               Designation = g.Key.Designation,
               PeriodId = g.Key.PeriodId,
               Quarter = g.Key.Quarter,

               ApprovalStatus = g.Key.ApprovalStatus,
               Remarks = g.Key.Remarks,

               KRAId = g.Select(x => x.k.Id).FirstOrDefault(),


               IsKRAEnded = DateTime.Now > g.Key.EndDate,

               CanEdit = g.Key.ApprovalStatus == "Pending" || g.Key.ApprovalStatus == "SendBack",

               //CanApprove = (role.Contains("hod") || role.Contains("manager") || role.Contains("admin"))
               //  && g.Key.ApprovalStatus == "Pending",
               //           CanApprove =
               //g.Key.ApprovalStatus == "Pending" &&
               //(
               //    g.Key.ReportingManagerId == user.UserID ||  
               //    role.Contains("admin") ||                    
               //    approverRoles.Contains(user.RoleId)         
               //),

               CanApprove = g.Key.ApprovalStatus == "Pending" &&
(
    role.Contains("admin") ||

    _context.ApprovalConfigurations.Any(c =>
        c.CompanyId == g.Key.CompanyId &&
        c.LocationId == g.Key.LocationId &&
        c.EmployeeCategoryT1 == g.Key.CategoryId &&
        c.ApprovalTypeId == 125 &&
        c.IsActive &&
        c.ApproverT1Json.Contains(user.RoleId.ToString())
    )
),
               // CanFillIDP = (role.Contains("hod") || role.Contains("manager") || role.Contains("admin")),
               CanFillIDP =
    g.Key.ReportingManagerId == user.UserID ||
    role.Contains("admin") ||
    approverRoles.Contains(user.RoleId),
               CanViewBehavioral =
    DateTime.Now > g.Key.EndDate &&
    (
        g.Key.Id == emp?.Id ||
        g.Key.ReportingManagerId == user.UserID ||
        role.Contains("admin") ||
        approverRoles.Contains(user.RoleId)
    )
           })
.ToList();

            return View(data);
        }




        [HttpPost]
        public async Task<IActionResult> ApproveSendBack([FromBody] KRApproveRequest data)
        {
            var kra = await _context.KRAEntries.FirstOrDefaultAsync(x => x.Id == data.Id);
            if (kra == null) return Json(new { success = false });

            string loggedUser = User.Identity?.Name ?? "";

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loggedUser);
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            var header = await _context.KRAHeaders
        .FirstOrDefaultAsync(x => x.Id == kra.KRAHeaderId);

            var emp = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(e => e.Id == header.EmployeeId);

            var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                c.CompanyId == emp.EmploymentDetails.CompanyId &&
                c.LocationId == emp.EmploymentDetails.LocationId &&
                c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                c.ApprovalTypeId == 125 &&
                c.IsActive
            );

            var approvers = System.Text.Json.JsonSerializer
                .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

            var history = await _context.KRAApprovalHistory
                .Where(x => x.KRAId == kra.Id)
                .ToListAsync();

          

            if (data.Status == "SendBack")
            {
                header.ApprovalStatus = "SendBack";
                header.Remarks = data.Remarks;
            }
            else
            {
                header.ApprovalStatus = "Approved"; //  your logic
            }
          

            //  SAVE HISTORY
            _context.KRAApprovalHistory.Add(new KRAApprovalHistory
            {
                KRAId = kra.Id,
                ApproverUserId = user.Id,
                ApproverRoleId = user.RoleId,
                Action = data.Status,
                Remarks = data.Remarks,
                ActionDate = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }


        public IActionResult Create(int? empId, int? periodId)
        {
            string loggedUser = User.Identity?.Name ?? "";

            var user = _context.Users.FirstOrDefault(u => u.Username == loggedUser);
            if (user == null) return Unauthorized();

            string role = user.RoleName.ToLower();

            bool isAdmin = role == "admin" || role == "super admin";

            ViewBag.IsAdmin = isAdmin;

            // ALWAYS LOAD DROPDOWNS (IMPORTANT)
            LoadDropdowns(role, loggedUser);

            if (!isAdmin)
            {
                var emp = _context.Employees
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Department)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Designation)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.ReportingManager)
                    .FirstOrDefault(e => e.EmployeeCode == loggedUser);

                if (emp == null) return Unauthorized();

                var model = new KRAViewModel
                {
                    EmployeeId = emp.Id,
                    Department = emp.EmploymentDetails?.Department?.DepartmentName,
                    Designation = emp.EmploymentDetails?.Designation?.DesignationName,
                    ReportingManager = emp.EmploymentDetails?.ReportingManager?.GetFullName()
                };

                return View(model);
            }

            return View(new KRAViewModel());
        }
        
        [HttpGet]
        public JsonResult GetEmployeeDetails(int id)
        {
            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.Department)
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.Designation)
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.ReportingManager)
                .FirstOrDefault(e => e.Id == id);

            if (emp == null) return Json(null);

            return Json(new
            {
                name = emp.GetFullName(),
                department = emp.EmploymentDetails?.Department?.DepartmentName,
                designation = emp.EmploymentDetails?.Designation?.DesignationName,
                reporting = emp.EmploymentDetails?.ReportingManager?.GetFullName()
            });
        }

        // ================= GET PERIOD =================
        [HttpGet]
        public JsonResult GetPeriodDetails(int id)
        {
            var p = _context.KRAPeriod.FirstOrDefault(x => x.Id == id);

            return Json(new
            {
                quarter = p.PeriodTitle,
                maxKRA = p.MaxKRA,
                isExpired = p.KRAEndDate < DateTime.Today
            });
        }
        [HttpGet]
        public JsonResult CheckKRAExists(int empId, int periodId)
        {
            bool exists = _context.KRAHeaders.Any(x => x.EmployeeId == empId && x.PeriodId == periodId);

            return Json(exists);
        }
        private void LoadDropdowns(string role, string loggedUser)
        {
            if (role == "admin" || role == "super admin")
            {
                ViewBag.IsAdmin = true;

                ViewBag.Employees = _context.Employees
                    .Where(e => e.Status == "Active")
                    .Select(e => new SelectListItem
                    {
                        Value = e.Id.ToString(),
                        Text = e.EmployeeCode + " - " + e.GetFullName()
                    }).ToList();
            }
            else
            {
                ViewBag.IsAdmin = false;

                var emp = _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.Department)
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.Designation)
                    .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.ReportingManager)
                    .FirstOrDefault(e => e.EmployeeCode == loggedUser);

                if (emp != null)
                {
                    ViewBag.EmployeeId = emp.Id;
                    ViewBag.EmployeeName = emp.GetFullName();
                    ViewBag.Department = emp.EmploymentDetails?.Department?.DepartmentName;
                    ViewBag.Designation = emp.EmploymentDetails?.Designation?.DesignationName;
                    ViewBag.Reporting = emp.EmploymentDetails?.ReportingManager?.GetFullName();
                }
            }

            ViewBag.Periods = _context.KRAPeriod
                .Where(p => p.KRAEndDate >= DateTime.Today)
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.PeriodTitle + " (" + p.Year + ")"
                }).ToList();
        }

        [HttpPost]
        public IActionResult Create(KRAViewModel model)
        {
            string loggedUser = User.Identity?.Name ?? "";

            var user = _context.Users.FirstOrDefault(u => u.Username == loggedUser);
            if (user == null) return Unauthorized();

            string role = user.RoleName?.ToLower() ?? "";

            int employeeId;

            // ================= GET EMPLOYEE =================
            if (role == "admin" || role == "super admin")
            {
                if (model.EmployeeId == 0)
                {
                    ModelState.AddModelError("", "Please select employee");
                    LoadDropdowns(role, loggedUser);
                    return View(model);
                }

                employeeId = model.EmployeeId;
            }
            else
            {
                var empUser = _context.Employees
                    .FirstOrDefault(e => e.EmployeeCode == loggedUser);

                if (empUser == null) return Unauthorized();

                employeeId = empUser.Id;
            }

            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.Department)
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.Designation)
                .Include(e => e.EmploymentDetails)
                .ThenInclude(ed => ed.ReportingManager)
                .FirstOrDefault(e => e.Id == employeeId);

            if (emp == null) return Unauthorized();

            var existingHeader = _context.KRAHeaders
                .FirstOrDefault(x => x.EmployeeId == employeeId && x.PeriodId == model.SelectedPeriodId);
            var period = _context.KRAPeriod
    .FirstOrDefault(p => p.Id == model.SelectedPeriodId);

            KRAHeader header;
            if (existingHeader != null)
            {
                header = existingHeader;

                // REMOVE OLD KRA
                var oldKras = _context.KRAEntries.Where(x => x.KRAHeaderId == header.Id).ToList();
                _context.KRAEntries.RemoveRange(oldKras);

                // REMOVE OLD SELF DEV
                var oldSelf = _context.SelfDevelopment
                    .FirstOrDefault(x => x.KRAHeaderId == header.Id);

                if (oldSelf != null)
                    _context.SelfDevelopment.Remove(oldSelf);

                // APPROVAL RESET
                var oldHistory = _context.KRAApprovalHistory
                    .Where(x => x.KRAId == header.Id)
                    .ToList();

                _context.KRAApprovalHistory.RemoveRange(oldHistory);

               
                header.Quarter = period != null
    ? $"{period.Year} - {period.PeriodTitle}"
    : model.Quarter;
                header.DepartmentName = emp.EmploymentDetails?.Department?.DepartmentName;
                header.DesignationName = emp.EmploymentDetails?.Designation?.DesignationName;
                header.ReportingManagerName = emp.EmploymentDetails?.ReportingManager?.GetFullName();

                //  RESET APPROVAL
                header.ApprovalStatus = "Pending";
                header.Remarks = null;

                _context.KRAHeaders.Update(header);
                _context.SaveChanges();
            }
            //if (existingHeader != null)
            //{
            //    // UPDATE CASE
            //    header = existingHeader;

            //    // Remove old child data
            //    var oldKras = _context.KRAEntries.Where(x => x.KRAHeaderId == header.Id).ToList();
            //    _context.KRAEntries.RemoveRange(oldKras);

            //    var oldSelf = _context.SelfDevelopment
            //        .FirstOrDefault(x => x.KRAHeaderId == header.Id);

            //    if (oldSelf != null)
            //        _context.SelfDevelopment.Remove(oldSelf);

            //    // Update snapshot (optional)
            //    header.Quarter = model.Quarter;
            //    header.DepartmentName = emp.EmploymentDetails?.Department?.DepartmentName;
            //    header.DesignationName = emp.EmploymentDetails?.Designation?.DesignationName;
            //    header.ReportingManagerName = emp.EmploymentDetails?.ReportingManager?.GetFullName();

            //    _context.KRAHeaders.Update(header);
            //    _context.SaveChanges();
            //}
            else
            {
                // INSERT CASE
                header = new KRAHeader
                {
                    EmployeeId = employeeId,
                    PeriodId = model.SelectedPeriodId,
                    Quarter = $"{period.Year} - {period.PeriodTitle}",


                    DepartmentName = emp.EmploymentDetails?.Department?.DepartmentName,
                    DesignationName = emp.EmploymentDetails?.Designation?.DesignationName,
                    ReportingManagerName = emp.EmploymentDetails?.ReportingManager?.GetFullName(),
                    ApprovalStatus = "Pending",   
                    Remarks = null,
                    CreatedBy = user.Id,
                    CreatedDate = DateTime.Now
                };

                _context.KRAHeaders.Add(header);
                _context.SaveChanges();
            }

            foreach (var item in model.KRAList ?? new List<KRAEntry>())
            {
                if (!string.IsNullOrWhiteSpace(item.KRATitle))
                {
                    var kra = new KRAEntry
                    {
                        KRAHeaderId = header.Id,
                        KRATitle = item.KRATitle,
                        KRADescription = item.KRADescription,
                        Measurement = item.Measurement,
                        Timeline = item.Timeline,
                        Weightage = item.Weightage,

                       
                    };

                    _context.KRAEntries.Add(kra);
                }
            }

            // ================= INSERT SELF DEVELOPMENT =================
            if (model.SelfDevelopment != null &&
                !string.IsNullOrWhiteSpace(model.SelfDevelopment.KRATitle))
            {
                var self = new SelfDevelopmentModel
                {
                    KRAHeaderId = header.Id,
                    KRATitle = model.SelfDevelopment.KRATitle,
                    Measurement = model.SelfDevelopment.Measurement,
                    Timeline = model.SelfDevelopment.Timeline,
                    Weightage = model.SelfDevelopment.Weightage
                };

                _context.SelfDevelopment.Add(self);
            }

            _context.SaveChanges();

            TempData["Success"] = "KRA Saved Successfully!";
            return RedirectToAction("List");
        }
        public IActionResult Edit(int empId, int periodId)
        {
            var kras = (from k in _context.KRAEntries
                        join h in _context.KRAHeaders on k.KRAHeaderId equals h.Id
                        where h.EmployeeId == empId && h.PeriodId == periodId
                        select k).ToList();

            var selfDev = (from s in _context.SelfDevelopment
                           join h in _context.KRAHeaders on s.KRAHeaderId equals h.Id
                           where h.EmployeeId == empId && h.PeriodId == periodId
                           select s).FirstOrDefault();

            var header = _context.KRAHeaders
                .FirstOrDefault(x => x.EmployeeId == empId && x.PeriodId == periodId);

            var vm = new KRAViewModel
            {
                EmployeeId = empId,
                SelectedPeriodId = periodId,
                Quarter = header?.Quarter,

                Department = header?.DepartmentName,          
                Designation = header?.DesignationName,        
                ReportingManager = header?.ReportingManagerName, 

                KRAList = kras,
                SelfDevelopment = selfDev ?? new SelfDevelopmentModel()
            };

            LoadDropdowns("admin", ""); // or your role logic

            return View("Create", vm);
        }

        [HttpGet]
        public JsonResult GetKRAForEdit(int empId, int periodId)
        {
            var kras = (from k in _context.KRAEntries
                        join h in _context.KRAHeaders on k.KRAHeaderId equals h.Id
                        where h.EmployeeId == empId && h.PeriodId == periodId
                        select k).ToList();

            var selfDev = (from s in _context.SelfDevelopment
                           join h in _context.KRAHeaders on s.KRAHeaderId equals h.Id
                           where h.EmployeeId == empId && h.PeriodId == periodId
                           select s).FirstOrDefault();

            return Json(new
            {
                kraList = kras,
                selfDevelopment = selfDev
            });
        }
        public IActionResult Behavioral(int empId, int periodId)
        {
            var header = _context.KRAHeaders
                .FirstOrDefault(x => x.EmployeeId == empId && x.PeriodId == periodId);

            if (header == null) return NotFound();

            var user = _context.Users.FirstOrDefault(u => u.Username == User.Identity.Name);

            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefault(e => e.Id == empId);

            var templates = _context.BehavioralTemplate
                .Where(x => x.Quarter == header.Quarter &&
                            x.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
                            x.Ref_LocationId == emp.EmploymentDetails.LocationId)
                .OrderBy(x => x.SrNo)
                .ToList();

            var ratings = _context.BehavioralRating
                .Where(x => x.KRAHeaderId == header.Id)
                .ToList();

            var data = templates.Select(t => new BehavioralVM
            {
                TemplateId = t.Id,
                SrNo = t.SrNo,
                Title = t.Title,
                Description = t.Description,

                SelfRating = ratings.FirstOrDefault(r => r.BehavioralTemplateId == t.Id)?.SelfRating,
                SelfRemark = ratings.FirstOrDefault(r => r.BehavioralTemplateId == t.Id)?.SelfRemark,

                HODRating = ratings.FirstOrDefault(r => r.BehavioralTemplateId == t.Id)?.HODRating,
                HODRemark = ratings.FirstOrDefault(r => r.BehavioralTemplateId == t.Id)?.HODRemark,

                adminRating = ratings.FirstOrDefault(r => r.BehavioralTemplateId == t.Id)?.adminRating,
                adminRemark = ratings.FirstOrDefault(r => r.BehavioralTemplateId == t.Id)?.adminRemark
            }).ToList();

            string role = user?.RoleName?.ToLower();

            bool isEmployee = role == "employee";
            bool isAdmin = role == "admin" || role == "super admin";

            bool isReportingHOD = (role == "hod" || role == "manager") &&
                emp.EmploymentDetails.ReportingManagerId == user.UserID;

            var model = new BehavioralPageVM
            {
                EmpId = empId,
                PeriodId = periodId,
                IsEmployee = isEmployee,
                IsAdmin = isAdmin,
                IsReportingHOD = isReportingHOD,
                Data = data
            };

            return View(model);
        }
        [HttpPost]
        public IActionResult SaveBehavioral(int empId, int periodId, List<BehavioralVM> data)
        {
            var header = _context.KRAHeaders
                .FirstOrDefault(x => x.EmployeeId == empId && x.PeriodId == periodId);

            var user = _context.Users.FirstOrDefault(u => u.Username == User.Identity.Name);
            var role = user.RoleName.ToLower();

            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefault(e => e.Id == empId);

            bool isReportingHOD = (role == "hod" || role == "manager") &&
                emp.EmploymentDetails.ReportingManagerId == user.UserID;

            bool isAdmin = role == "admin" || role == "super admin";

            foreach (var item in data)
            {
                var existing = _context.BehavioralRating
                    .FirstOrDefault(x => x.KRAHeaderId == header.Id && x.BehavioralTemplateId == item.TemplateId);

                if (existing == null)
                {
                    existing = new BehavioralRating
                    {
                        KRAHeaderId = header.Id,
                        BehavioralTemplateId = item.TemplateId,
                        CreatedBy = user.Id
                    };
                    _context.BehavioralRating.Add(existing);
                }

                // EMPLOYEE
                if (role == "employee" || isAdmin)
                {
                    existing.SelfRating = item.SelfRating;
                    existing.SelfRemark = item.SelfRemark;
                }

                // HOD (ONLY REPORTING)
                if (isReportingHOD || isAdmin)
                {
                    existing.HODRating = item.HODRating;
                    existing.HODRemark = item.HODRemark;
                }

                // ADMIN
                if (isAdmin)
                {
                    existing.adminRating = item.adminRating;
                    existing.adminRemark = item.adminRemark;
                }
            }

            _context.SaveChanges();

            return RedirectToAction("List");
        }
      

        public IActionResult IDP(int empId, int periodId)
        {
            var header = _context.KRAHeaders
                .FirstOrDefault(x => x.EmployeeId == empId && x.PeriodId == periodId);

            if (header == null) return NotFound();

            var idp = _context.IDP
                .FirstOrDefault(x => x.KRAHeaderId == header.Id);

            var vm = new IDPVM
            {
                EmployeeId = empId,
                PeriodId = periodId,

                EmployeeStrength = idp?.EmployeeStrength,
                DevelopmentAreas = idp?.DevelopmentAreas,
                LearningNeeds = idp?.LearningNeeds
            };

            return View(vm);
        }


        [HttpPost]
        public IActionResult SaveIDP(IDPVM model)
        {
            var header = _context.KRAHeaders
                .FirstOrDefault(x => x.EmployeeId == model.EmployeeId && x.PeriodId == model.PeriodId);

            if (header == null) return NotFound();

            var user = _context.Users.FirstOrDefault(u => u.Username == User.Identity.Name);
            var role = user.RoleName.ToLower();

            var emp = _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefault(e => e.Id == model.EmployeeId);

            var approverRoles = new List<int>();

            var config = _context.ApprovalConfigurations
                .FirstOrDefault(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId == 125 &&
                    c.IsActive
                );

            if (config != null && !string.IsNullOrEmpty(config.ApproverT1Json))
            {
                var parsed = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                approverRoles = parsed.Select(x => x.RoleID).ToList();
            }

            bool isAdmin = role == "admin" || role == "super admin";

            bool isReportingManager =
                emp?.EmploymentDetails?.ReportingManagerId == user.UserID;

            bool isApprover =
                isAdmin ||
                isReportingManager ||
                approverRoles.Contains(user.RoleId);

            if (!isApprover)
            {
                return Unauthorized();
            }

            var existing = _context.IDP
                .FirstOrDefault(x => x.KRAHeaderId == header.Id);

            if (existing == null)
            {
                existing = new IDP
                {
                    KRAHeaderId = header.Id,
                    CreatedBy = user.Id
                };
                _context.IDP.Add(existing);
            }

            existing.EmployeeStrength = model.EmployeeStrength;
            existing.DevelopmentAreas = model.DevelopmentAreas;
            existing.LearningNeeds = model.LearningNeeds;

            _context.SaveChanges();

            TempData["Success"] = "IDP saved successfully";

            return RedirectToAction("List");
        }
        public IActionResult ViewKRA(int empId, int periodId)
        {
            var emp = _context.Employees
                .Include(e => e.EmploymentDetails).ThenInclude(ed => ed.Department)
                .Include(e => e.EmploymentDetails).ThenInclude(ed => ed.Designation)
                .Include(e => e.EmploymentDetails).ThenInclude(ed => ed.ReportingManager)
                .FirstOrDefault(e => e.Id == empId);

            var header = _context.KRAHeaders
                .FirstOrDefault(x => x.EmployeeId == empId && x.PeriodId == periodId);

            var kras = _context.KRAEntries
                .Where(x => x.KRAHeaderId == header.Id)
                .ToList();

            var selfDev = _context.SelfDevelopment
                .FirstOrDefault(x => x.KRAHeaderId == header.Id);
            var behavioral = (from t in _context.BehavioralTemplate
                              join r in _context.BehavioralRating
                              on t.Id equals r.BehavioralTemplateId into temp
                              from r in temp
                                  .Where(x => x.KRAHeaderId == header.Id)
                                  .DefaultIfEmpty()

                              where t.Quarter == header.Quarter

                              select new BehavioralVM
                              {
                                  Title = t.Title,
                                  Description = t.Description,

                                  SelfRating = r != null ? r.SelfRating : null,
                                  HODRating = r != null ? r.HODRating : null,
                                  adminRating = r != null ? r.adminRating : null,

                                  SelfRemark = r != null ? r.SelfRemark : null,
                                  HODRemark = r != null ? r.HODRemark : null,
                                  adminRemark = r != null ? r.adminRemark : null
                              }).ToList();

            var idp = _context.IDP
                .FirstOrDefault(x => x.KRAHeaderId == header.Id);

            var vm = new KRAViewPageVM
            {
                EmployeeName = emp.GetFullName(),
                Department = emp.EmploymentDetails?.Department?.DepartmentName,
                Designation = emp.EmploymentDetails?.Designation?.DesignationName,
                ReportingManager = emp.EmploymentDetails?.ReportingManager?.GetFullName(),
                Quarter = header.Quarter,

                KRAList = kras,
                SelfDevelopment = selfDev,

                BehavioralList = behavioral,   
                IDP = idp                     
            };

            return View(vm);
        }
    }
}
public class KRApproveRequest
{
    public int Id { get; set; }
    public string Status { get; set; }
    public string Remarks { get; set; }
}