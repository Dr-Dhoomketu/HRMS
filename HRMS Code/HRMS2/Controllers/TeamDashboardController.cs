using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    [Authorize]
    public class TeamDashboardController : Controller
    {
        private readonly HRMSDbContext _context;

        public TeamDashboardController(HRMSDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            int userId = Convert.ToInt32(
                User.FindFirstValue(ClaimTypes.NameIdentifier));

            bool isAdmin =
                User.IsInRole("Admin") ||
                User.IsInRole("Super Admin") ||
                User.IsInRole("HR");

            // =========================================
            // Employee Access Logic
            // =========================================

            List<int> employeeIds;

            if (isAdmin)
            {
                // Admin / HR / Super Admin -> All Employees
                employeeIds = await _context.EmploymentDetails
                    .Select(x => x.EmployeeId)
                    .Distinct()
                    .ToListAsync();
            }
            else
            {
                // Reporting Manager -> Only Under Employees
                employeeIds = await _context.EmploymentDetails
                    .Where(x => x.ReportingManagerId == userId)
                    .Select(x => x.EmployeeId)
                    .Distinct()
                    .ToListAsync();
            }

            DateTime today = DateTime.Today;
            int year = today.Year;

            TeamDashboardVM model = new TeamDashboardVM();

            // =========================================
            // If No Employees Found
            // =========================================

            if (!employeeIds.Any())
            {
                return View(model);
            }

            // =========================================
            // Total Employees
            // =========================================

            model.TotalEmployees = employeeIds.Count;

            // =========================================
            // Present Today
            // Status = P
            // =========================================

            model.PresentToday = await _context.Attendance
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeId) &&
                    x.ADate.Date == today &&
                    x.Status == "P");

            // =========================================
            // Absent Today
            // Status = A
            // =========================================

            model.AbsentToday = await _context.Attendance
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeId) &&
                    x.ADate.Date == today &&
                    x.Status == "A");

            // =========================================
            // Leave Today
            // =========================================

            model.LeaveToday = await _context.LeaveApply
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.StartDate.Date <= today &&
                    x.EndDate.Date >= today &&
                    x.ApprovalStatus == "Approved");

            // =========================================
            // WFH Today
            // LeaveTypeID = 44
            // =========================================

            model.WfhToday = await _context.LeaveApply
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.LeaveTypeID == 44 &&
                    x.StartDate.Date <= today &&
                    x.EndDate.Date >= today &&
                    x.ApprovalStatus == "Approved");

            // =========================================
            // Pending Approvals
            // =========================================

            model.PendingApprovals = await _context.LeaveApply
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.ApprovalStatus == "Pending");

            // =========================================
            // Approval Requests
            // =========================================

            model.ApprovalRequests = await _context.LeaveApply
                .Where(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.ApprovalStatus == "Pending")
                .Select(x => new ApprovalRequestVM
                {
                    EmployeeName = x.EmployeeName,
                    RequestType = x.LeaveTypeID == 44
                        ? "WFH"
                        : "Leave",

                    FromDate = x.StartDate,
                    ToDate = x.EndDate,
                    Reason = x.Reason,
                    Status = x.ApprovalStatus
                })
                .ToListAsync();

            // =========================================
            // Monthly Leave Trend
            // =========================================

            model.MonthlyLeaveTrend = await _context.LeaveApply
                .Where(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.StartDate.Year == year)
                .GroupBy(x => x.StartDate.Month)
                .Select(g => new MonthlyLeaveTrendVM
                {
                    MonthNo = g.Key,

                    MonthName = System.Globalization
                        .CultureInfo.CurrentCulture
                        .DateTimeFormat
                        .GetAbbreviatedMonthName(g.Key),

                    Pending = g.Count(x =>
                        x.ApprovalStatus == "Pending"),

                    Approved = g.Count(x =>
                        x.ApprovalStatus == "Approved")
                })
                .OrderBy(x => x.MonthNo)
                .ToListAsync();

            // =========================================
            // Attendance By Employee
            // =========================================

            model.EmployeeAttendance = await _context.Attendance
                .Where(x =>
                    employeeIds.Contains(x.EmployeeId) &&
                    x.ADate.Year == year)
                .Join(
                    _context.Employees,
                    attendance => attendance.EmployeeId,
                    emp => emp.Id,
                    (attendance, emp) => new
                    {
                        attendance.Status,
                        attendance.EmployeeId,
                        EmployeeName = emp.FirstName
                    })
                .GroupBy(x => x.EmployeeName)
                .Select(g => new EmployeeAttendanceVM
                {
                    EmployeeName = g.Key,

                    Percentage =
                        (g.Count(x => x.Status == "P") * 100)
                        /
                        (g.Count() == 0 ? 1 : g.Count())
                })
                .OrderByDescending(x => x.Percentage)
                .Take(10)
                .ToListAsync();

            // =========================================
            // Leave Type Distribution
            // =========================================

            int totalLeave = await _context.LeaveApply
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.ApprovalStatus == "Approved");

            int sick = await _context.LeaveApply
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.LeaveTypeID == 43);

            int casual = await _context.LeaveApply
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.LeaveTypeID == 44);

            int earned = await _context.LeaveApply
                .CountAsync(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.LeaveTypeID == 45);

            model.LeaveDistribution = new LeaveDistributionVM
            {
                Sick = totalLeave == 0
                    ? 0
                    : (sick * 100) / totalLeave,

                Casual = totalLeave == 0
                    ? 0
                    : (casual * 100) / totalLeave,

                Earned = totalLeave == 0
                    ? 0
                    : (earned * 100) / totalLeave
            };

            // =========================================
            // WFH Trend
            // =========================================

            model.WfhTrend = await _context.LeaveApply
                .Where(x =>
                    employeeIds.Contains(x.EmployeeID) &&
                    x.LeaveTypeID == 44 &&
                    x.StartDate.Year == year &&
                    x.ApprovalStatus == "Approved")
                .GroupBy(x => x.StartDate.Month)
                .Select(g => new WfhTrendVM
                {
                    MonthNo = g.Key,

                    MonthName = System.Globalization
                        .CultureInfo.CurrentCulture
                        .DateTimeFormat
                        .GetAbbreviatedMonthName(g.Key),

                    Count = g.Count()
                })
                .OrderBy(x => x.MonthNo)
                .ToListAsync();

            ViewBag.Departments = await _context.DepartmentMasters
                .Where(d => d.IsActive)
                .OrderBy(d => d.DepartmentName)
                .ToListAsync();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AddSchedule(string topic, DateTime timestamp, string description)
        {
            if (string.IsNullOrEmpty(topic))
            {
                return Json(new { success = false, message = "Topic is required." });
            }

            var username = User.FindFirstValue(ClaimTypes.Name);
            var manager = await _context.Employees
                .Include(e => e.EmploymentDetails)
                .FirstOrDefaultAsync(e => e.EmployeeCode == username);

            if (manager == null || manager.EmploymentDetails == null || manager.EmploymentDetails.DepartmentId == null)
            {
                return Json(new { success = false, message = "Manager or department not found." });
            }

            int deptId = manager.EmploymentDetails.DepartmentId.Value;
            int companyId = manager.EmploymentDetails.CompanyId;
            int locationId = manager.EmploymentDetails.LocationId;

            // Find all active employees in that department
            var employeesInDept = await _context.EmploymentDetails
                .Include(ed => ed.Employee)
                .Where(ed => ed.DepartmentId == deptId && ed.Employee.Status == "Active")
                .ToListAsync();

            if (!employeesInDept.Any())
            {
                return Json(new { success = false, message = "No active employees found in your department." });
            }

            foreach (var ed in employeesInDept)
            {
                var notification = new Notification
                {
                    Title = "📅 Department Meeting Scheduled",
                    Message = $"Topic: {topic}\nDate/Time: {timestamp:dd MMM yyyy, hh:mm tt}\nDescription: {description}",
                    EmployeeId = ed.EmployeeId.ToString(),
                    EmployeeName = ed.Employee != null ? ed.Employee.GetFullName() : "",
                    CompanyId = companyId,
                    LocationId = locationId == 0 ? (int?)null : locationId,
                    ChangedByUserId = manager.Id.ToString(),
                    ChangedByUserName = manager.GetFullName(),
                    CreatedOn = DateTime.Now,
                    IsRead = false,
                    ActionType = "Meeting"
                };
                _context.Notifications.Add(notification);
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Meeting scheduled and {employeesInDept.Count} department members notified!" });
        }

        [HttpPost]
        public async Task<IActionResult> AddRequest(int departmentId, string title, string message)
        {
            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(message))
            {
                return Json(new { success = false, message = "Title and message are required." });
            }

            var username = User.FindFirstValue(ClaimTypes.Name);
            var sender = await _context.Employees
                .Include(e => e.EmploymentDetails)
                    .ThenInclude(ed => ed.Department)
                .FirstOrDefaultAsync(e => e.EmployeeCode == username);

            if (sender == null || sender.EmploymentDetails == null)
            {
                return Json(new { success = false, message = "Sender not found." });
            }

            var targetDept = await _context.DepartmentMasters.FindAsync(departmentId);
            string targetDeptName = targetDept?.DepartmentName ?? "Department";

            // Find all active employees in the target department
            var recipients = await _context.EmploymentDetails
                .Include(ed => ed.Employee)
                .Where(ed => ed.DepartmentId == departmentId && ed.Employee.Status == "Active")
                .ToListAsync();

            if (!recipients.Any())
            {
                return Json(new { success = false, message = $"No active employees found in the {targetDeptName} department." });
            }

            string senderDeptName = sender.EmploymentDetails.Department?.DepartmentName ?? "N/A";

            foreach (var ed in recipients)
            {
                var notification = new Notification
                {
                    Title = $"📩 New Request: {title}",
                    Message = $"From: {sender.GetFullName()} (Department: {senderDeptName})\n\n{message}",
                    EmployeeId = ed.EmployeeId.ToString(),
                    EmployeeName = ed.Employee != null ? ed.Employee.GetFullName() : "",
                    CompanyId = ed.CompanyId,
                    LocationId = ed.LocationId == 0 ? (int?)null : ed.LocationId,
                    ChangedByUserId = sender.Id.ToString(),
                    ChangedByUserName = sender.GetFullName(),
                    CreatedOn = DateTime.Now,
                    IsRead = false,
                    ActionType = "Request"
                };
                _context.Notifications.Add(notification);
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Request sent to {recipients.Count} members of the {targetDeptName} department!" });
        }
    }
}



//using HRMS2.Data;
//using HRMS2.ViewModels;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using System.Security.Claims;

//namespace HRMS2.Controllers
//{
//    //[Authorize(Roles = "Team,Admin,Super Admin,Supervisor,HR")]
//    [Authorize]
//    public class TeamDashboardController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public TeamDashboardController(HRMSDbContext context)
//        {
//            _context = context;
//        }

//        public async Task<IActionResult> Index()
//        {
//            int userId = Convert.ToInt32(
//                User.FindFirstValue(ClaimTypes.NameIdentifier));

//            bool isAdmin =
//                User.IsInRole("Admin") ||
//                User.IsInRole("Super Admin") ||
//                User.IsInRole("HR");

//            // =========================================
//            // Employee Access
//            // =========================================
//            var employeeIds = await _context.EmploymentDetails
//                .Where(x =>
//                    isAdmin ||
//                    x.EmployeeId == userId ||
//                    x.ReportingManagerId == userId)
//                .Select(x => x.EmployeeId)
//                .Distinct()
//                .ToListAsync();

//            DateTime today = DateTime.Today;
//            int year = today.Year;

//            TeamDashboardVM model = new TeamDashboardVM();

//            // =========================================
//            // Cards
//            // =========================================
//            model.TotalEmployees = employeeIds.Count;

//            model.LeaveToday = await _context.LeaveApply
//                .CountAsync(x =>
//                    employeeIds.Contains(x.EmployeeID) &&
//                    x.StartDate.Date <= today &&
//                    x.EndDate.Date >= today &&
//                    x.ApprovalStatus == "Approved");

//            model.WfhToday = await _context.LeaveApply
//                .CountAsync(x =>
//                    employeeIds.Contains(x.EmployeeID) &&
//                    x.LeaveTypeID == 44 &&
//                    x.StartDate.Date <= today &&
//                    x.EndDate.Date >= today &&
//                    x.ApprovalStatus == "Approved");

//            // =========================================
//            // Leave Type Distribution
//            // =========================================
//            int totalLeave = await _context.LeaveApply
//                .CountAsync(x =>
//                    employeeIds.Contains(x.EmployeeID) &&
//                    x.ApprovalStatus == "Approved");

//            int sick = await _context.LeaveApply
//                .CountAsync(x =>
//                    employeeIds.Contains(x.EmployeeID) &&
//                    x.LeaveTypeID == 43);

//            int casual = await _context.LeaveApply
//                .CountAsync(x =>
//                    employeeIds.Contains(x.EmployeeID) &&
//                    x.LeaveTypeID == 44);

//            int earned = await _context.LeaveApply
//                .CountAsync(x =>
//                    employeeIds.Contains(x.EmployeeID) &&
//                    x.LeaveTypeID == 45);

//            model.LeaveDistribution = new LeaveDistributionVM
//            {
//                Sick = totalLeave == 0 ? 0 : (sick * 100) / totalLeave,
//                Casual = totalLeave == 0 ? 0 : (casual * 100) / totalLeave,
//                Earned = totalLeave == 0 ? 0 : (earned * 100) / totalLeave
//            };

//            // =========================================
//            // WFH Trend Monthly
//            // =========================================
//            model.WfhTrend = await _context.LeaveApply
//                .Where(x =>
//                    employeeIds.Contains(x.EmployeeID) &&
//                    x.LeaveTypeID == 44 &&
//                    x.StartDate.Year == year &&
//                    x.ApprovalStatus == "Approved")
//                .GroupBy(x => x.StartDate.Month)
//                .Select(g => new WfhTrendVM
//                {
//                    MonthNo = g.Key,
//                    MonthName = System.Globalization
//                        .CultureInfo.CurrentCulture
//                        .DateTimeFormat
//                        .GetAbbreviatedMonthName(g.Key),

//                    Count = g.Count()
//                })
//                .OrderBy(x => x.MonthNo)
//                .ToListAsync();

//            return View(model);
//        }
//    }
//}



