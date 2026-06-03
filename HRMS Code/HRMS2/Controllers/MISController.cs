using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    [Authorize]
    public class MISController : Controller
    {
        private readonly HRMSDbContext _db;
        public MISController(HRMSDbContext db)
        {
            _db = db;
        }
        //      public IActionResult Index()
        //{
        //	var data = _db.MISAttendanceRegularizations
        //.Include(x => x.Employee)
        //.ToList();
        //	//var data = _db.MISAttendanceRegularizations.ToList();
        //	return View(data);
        //      }
        public async Task<IActionResult> Index()
        {
            int loggedUserId = _db.Users
                .Where(u => u.Username == User.Identity.Name)
                .Select(u => u.UserID)
                .FirstOrDefault();

            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.UserID == loggedUserId);

            var role = await _db.Roles
                .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

            int loggedRoleId = user.RoleId;

            var data = await _db.MISAttendanceRegularizations
                .Include(x => x.Employee)
                    .ThenInclude(e => e.EmploymentDetails)
                .ToListAsync();

            foreach (var item in data)
            {
                item.CanApprove = false;

                if (item.EmployeeId == loggedUserId)
                    continue;

                if (item.ApprovalStatus != "Pending")
                    continue;

                var emp = await _db.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == item.EmployeeId);

                if (emp?.EmploymentDetails == null)
                    continue;

                var config = await _db.ApprovalConfigurations
                    .FirstOrDefaultAsync(c =>
                        c.CompanyId == emp.EmploymentDetails.CompanyId &&
                        c.LocationId == emp.EmploymentDetails.LocationId &&
                        c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                        c.ApprovalTypeId == 133 &&
                        c.IsActive);

                if (config == null)
                    continue;

                var approvers = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null)
                    continue;

                var myRole = approvers
                    .FirstOrDefault(a => a.RoleID == loggedRoleId);

                if (myRole == null)
                    continue;

                var history = await _db.MISApprovalHistory
                    .Where(h => h.MISId == item.Id)
                    .ToListAsync();

                bool sameLevel = approvers
                    .Select(a => a.Level)
                    .Distinct()
                    .Count() == 1;

                if (sameLevel)
                {
                    if (!history.Any())
                        item.CanApprove = true;

                    continue;
                }

                var approvedLevels = history
                    .Select(h => approvers
                        .First(a => a.RoleID == h.ApproverRoleId).Level)
                    .Distinct()
                    .ToList();

                int lowestLevel = approvers.Min(a => a.Level);

                if (!approvedLevels.Any())
                {
                    if (myRole.Level == lowestLevel)
                        item.CanApprove = true;

                    continue;
                }

                int highestApproved = approvedLevels.Max();

                int nextLevel = approvers
                    .Where(a => a.Level > highestApproved)
                    .Select(a => a.Level)
                    .OrderBy(x => x)
                    .FirstOrDefault();

                if (myRole.Level == nextLevel)
                    item.CanApprove = true;
            }

            return View(data);
        }
        public async Task<IActionResult> MisspunchAttendance(int? attendanceId)
        {
            if (attendanceId == null || attendanceId <= 0)
            {
                return BadRequest("Invalid ID");
            }
            Attendance? attendanceData = await _db.Attendance.FindAsync(attendanceId);
            if (attendanceData == null)
            {
                return NotFound("Attendance data not found");
            }
            MISAttendanceRegularization? MISData = new MISAttendanceRegularization
            {
                Id = 0,
                EmployeeId = attendanceData.EmployeeId,
                AttendanceId = attendanceData.Id,
                AttendanceDate = DateOnly.FromDateTime(attendanceData.ADate),
                InTime = attendanceData.InTime,

                OutTime = attendanceData.OutTime,
                Status = 0 // Approval Pending
            };
            var emp = await _db.Employees
    .AsNoTracking()
    .Include(e => e.EmploymentDetails)
        .ThenInclude(ed => ed.Designation)
    .Include(e => e.EmploymentDetails)
        .ThenInclude(ed => ed.Department)
    .Include(e => e.EmploymentDetails)
        .ThenInclude(ed => ed.EmployeeCategory)
    .FirstOrDefaultAsync(e => e.Id == attendanceData.EmployeeId);

            ViewBag.EmployeeName = emp?.GetFullName() ?? "";
            ViewBag.EmployeeCode = emp?.EmployeeCode ?? "";
            ViewBag.EmpDesg = emp?.EmploymentDetails?.Designation?.DesignationName ?? "";

            ViewBag.EmpDept = emp?.EmploymentDetails?.Department?.DepartmentName ?? "";

            ViewBag.EmpCatg = emp?.EmploymentDetails?.EmployeeCategory?.CategoryName ?? "";
            return View(MISData);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MisspunchAttendance(MISAttendanceRegularization? model)
        {
            if (model == null)
            {
                return BadRequest("Invalid data");
            }
            var attendance_data = await _db.Attendance.Where(a => a.Id == model.AttendanceId).FirstOrDefaultAsync();
            if (attendance_data == null)
            {
                return BadRequest("Invalid data");
            }
            if (!ModelState.IsValid)
            {

                var emp = await _db.Employees
    .AsNoTracking()
    .Include(e => e.EmploymentDetails)
        .ThenInclude(ed => ed.Designation)
    .Include(e => e.EmploymentDetails)
        .ThenInclude(ed => ed.Department)
    .Include(e => e.EmploymentDetails)
        .ThenInclude(ed => ed.EmployeeCategory)
    .FirstOrDefaultAsync(e => e.Id == model.EmployeeId);
                ViewBag.EmployeeCode = emp?.EmployeeCode ?? "";
                ViewBag.EmployeeName = emp?.GetFullName() ?? "";

                ViewBag.EmpDesg = emp?.EmploymentDetails?.Designation?.DesignationName ?? "";

                ViewBag.EmpDept = emp?.EmploymentDetails?.Department?.DepartmentName ?? "";

                ViewBag.EmpCatg = emp?.EmploymentDetails?.EmployeeCategory?.CategoryName ?? "";
                return View(model);
            }

            await _db.MISAttendanceRegularizations.AddAsync(model);
            attendance_data.Status = "Pending MIS Request";
            _db.Attendance.Update(attendance_data);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Missed punch attendance regularization request submitted successfully.";
            return RedirectToAction("Index", "AttendanceView");
        }
        [HttpPost]
        [Route("MIS/ApproveReject")]
        public async Task<IActionResult> ApproveReject([FromBody] MISApproveRequest data)
        {
            try
            {
                var mis = await _db.MISAttendanceRegularizations
                    .FirstOrDefaultAsync(x => x.Id == data.id);

                if (mis == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "MIS request not found"
                    });
                }

                int loggedUserId = _db.Users
                    .Where(u => u.Username == User.Identity.Name)
                    .Select(u => u.UserID)
                    .FirstOrDefault();

                var user = await _db.Users
                    .FirstOrDefaultAsync(u => u.UserID == loggedUserId);

                if (user == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "User not found"
                    });
                }

                var role = await _db.Roles
                    .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

                var emp = await _db.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == mis.EmployeeId);

                if (emp?.EmploymentDetails == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Employment details missing"
                    });
                }

                // APPROVAL CONFIGURATION
                var config = await _db.ApprovalConfigurations
                    .FirstOrDefaultAsync(c =>
                        c.CompanyId == emp.EmploymentDetails.CompanyId &&
                        c.LocationId == emp.EmploymentDetails.LocationId &&
                        c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                        c.ApprovalTypeId == 133 &&
                        c.IsActive);

                if (config == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Approval configuration not found"
                    });
                }

                var approvers = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null || !approvers.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = "Approver configuration missing"
                    });
                }

                // CHECK USER CAN APPROVE
                var myRole = approvers
                    .FirstOrDefault(a => a.RoleID == user.RoleId);

                if (myRole == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "You are not authorized to approve"
                    });
                }

                // GET APPROVAL HISTORY
                var history = await _db.MISApprovalHistory
                    .Where(x => x.MISId == mis.Id)
                    .ToListAsync();

                // REJECT
                if (data.status == "Rejected")
                {
                    mis.ApprovalStatus = "Rejected";
                    mis.Status = 2;
                }
                else
                {
                    // APPROVE

                    bool sameLevel = approvers
                        .Select(a => a.Level)
                        .Distinct()
                        .Count() == 1;

                    // SINGLE LEVEL APPROVAL
                    if (sameLevel)
                    {
                        mis.ApprovalStatus = "Approved";
                        mis.Status = 1;

                        // UPDATE ATTENDANCE
                        var attendanceData = await _db.Attendance
                            .FindAsync(mis.AttendanceId);

                        if (attendanceData != null)
                        {
                            attendanceData.InTime =
                                mis.InTime ?? attendanceData.InTime;

                            attendanceData.OutTime =
                                mis.OutTime ?? attendanceData.OutTime;

                            attendanceData.Status = "MIS Approved";

                            _db.Attendance.Update(attendanceData);
                        }
                    }
                    else
                    {
                        // MULTI LEVEL APPROVAL

                        var approvedLevels = history
                            .Select(h => approvers
                                .First(a => a.RoleID == h.ApproverRoleId).Level)
                            .Distinct()
                            .ToList();

                        // ADD CURRENT APPROVER LEVEL
                        approvedLevels.Add(myRole.Level);

                        int maxLevel = approvers.Max(a => a.Level);

                        bool finalApproval =
                            approvedLevels.Max() == maxLevel;

                        // FINAL APPROVAL
                        if (finalApproval)
                        {
                            mis.ApprovalStatus = "Approved";
                            mis.Status = 1;

                            // UPDATE ATTENDANCE
                            var attendanceData = await _db.Attendance
                                .FindAsync(mis.AttendanceId);

                            if (attendanceData != null)
                            {
                                attendanceData.InTime =
                                    mis.InTime ?? attendanceData.InTime;

                                attendanceData.OutTime =
                                    mis.OutTime ?? attendanceData.OutTime;

                                attendanceData.Status = "MIS Approved";

                                _db.Attendance.Update(attendanceData);
                            }
                        }
                        else
                        {
                            // STILL PENDING
                            mis.ApprovalStatus = "Pending";
                            mis.Status = 0;
                        }
                    }
                }

                // SAVE APPROVAL DETAILS
                mis.ApprovedBy = user.Username;
                mis.ApprovedOn = DateTime.Now;
                mis.Remarks = data.remarks;

                // SAVE APPROVAL HISTORY
                _db.MISApprovalHistory.Add(new MISApprovalHistory
                {
                    MISId = mis.Id,
                    ApproverUserId = loggedUserId,
                    ApproverRoleId = user.RoleId,
                    ApproverRoleName = role?.RoleName,
                    Action = data.status,
                    Remarks = data.remarks,
                    ActionDate = DateTime.Now
                });

                _db.MISAttendanceRegularizations.Update(mis);

                await _db.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = "MIS request " + data.status + " successfully"
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

    }
}
public class MISApproveRequest
{
    public int id { get; set; }

    public string status { get; set; }

    public string remarks { get; set; }
}

public class ApproverRoleLevel
{
    public int RoleID { get; set; }

    public int Level { get; set; }
}