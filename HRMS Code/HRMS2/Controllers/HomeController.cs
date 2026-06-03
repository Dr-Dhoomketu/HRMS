using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    //[Authorize(Roles = "Employee,Supervisor,HOD,HR,HR Manager,Admin,Super Admin,MD")]
    [Authorize]
    public class HomeController : Controller
    {
        private readonly HRMSDbContext _db;

        public HomeController(HRMSDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index(
            int? month,
            int? year,
            string? eventFilter,
            DateTime? holidayDate)
        {
            var userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
                return View(new SelfDashboardVM());

            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);

            if (user == null)
                return View(new SelfDashboardVM());

            string empCode = user.Username;

            var dashboard = new SelfDashboardVM
            {
                LeaveSummary = new List<LeaveSummaryVM>(),
                Celebrations = new List<CelebrationVM>(),
                Notifications = new List<NotificationVM>(),
                EmployeeStatuses = new List<EmployeeStatusVM>(),
                SelectedMonth = month ?? DateTime.Today.Month,
                SelectedYear = year ?? DateTime.Today.Year
            };

            DateTime today = DateTime.Today;
            DateTime next30Days = today.AddDays(30);

            bool isSuperAdmin =
                user.RoleName == "Super Admin" ||
                user.RoleName == "SUPERADMIN";

            bool isAdminHR =
                user.RoleName == "Admin" ||
                user.RoleName == "HR" ||
                isSuperAdmin;

            // =====================================================
            // EMPLOYEE MASTER LIST
            // =====================================================

            var employeesQuery = _db.Employees
                .Include(x => x.EmploymentDetails)
                .Where(x => x.Status == "Active");

            if (!isSuperAdmin)
            {
                employeesQuery = employeesQuery.Where(x =>
                    x.EmploymentDetails.CompanyId == user.CompanyId &&
                    x.EmploymentDetails.LocationId == user.Locationid);
            }

            var employees = await employeesQuery.ToListAsync();

            var loginEmployee = employees
                .FirstOrDefault(x => x.EmployeeCode == empCode);

            // =====================================================
            // FILTER EMPLOYEES (Role Wise)
            // =====================================================

            IEnumerable<Employee> filteredEmployees = employees;

            if (!isAdminHR)
            {
                if (loginEmployee != null)
                {
                    bool isManager = employees.Any(x =>
                        x.Id == loginEmployee.Id);

                    if (isManager)
                    {
                        filteredEmployees = employees.Where(x =>
                            x.Id == loginEmployee.Id ||
                            x.Id == loginEmployee.Id);
                    }
                    else
                    {
                        filteredEmployees = employees.Where(x =>
                            x.Id == loginEmployee.Id);
                    }
                }
                else
                {
                    filteredEmployees = new List<Employee>();
                }
            }

            // =====================================================
            // NOTIFICATIONS (LEAVE)
            // =====================================================
            var employeeIds = filteredEmployees
                .Select(x => x.Id)
                .ToList();

            DateTime todayDate = today.Date;
            DateTime tomorrowDate = todayDate.AddDays(1);

            dashboard.Notifications = await _db.LeaveApply
                .Where(l =>
                    employeeIds.Contains(l.EmployeeID) &&
                    l.StartDate.Date >= todayDate &&
                    l.StartDate.Date <= tomorrowDate &&
                    (l.ApprovalStatus == "Approved" ||
                     l.ApprovalStatus == "Pending"))
                .OrderBy(x => x.StartDate)
                .Select(x => new NotificationVM
                {
                    EmployeeName = x.EmployeeName,
                    EmployeeCode = x.EmployeeID.ToString(),
                    LeaveType = x.DayType,
                    Status = x.ApprovalStatus,
                    StartDate = x.StartDate
                })
                .ToListAsync();

            // =====================================================
            // ANNOUNCEMENTS & HR NOTIFICATIONS
            // =====================================================
            string empIdStr = loginEmployee != null ? loginEmployee.Id.ToString() : "";
            string deptIdStr = user.Department.HasValue ? "Dept_" + user.Department.Value.ToString() : "";

            dashboard.Announcements = await _db.Notifications
                .Where(x => 
                    x.ActionType == "Announcement" ||
                    (x.ActionType == "Notification" && 
                        (x.EmployeeId == "All" || x.EmployeeId == empIdStr || x.EmployeeId == deptIdStr)
                    )
                )
                .OrderByDescending(x => x.CreatedOn)
                .Select(x => new AnnouncementVM
                {
                    Title = x.Title,
                    Description = x.Message,
                    PublishDate = x.CreatedOn
                })
                .Take(10)
                .ToListAsync();

            // =====================================================
            // MONTH SUMMARY
            // =====================================================

            DateTime monthStart =
                new DateTime(today.Year, today.Month, 1);

            DateTime monthEnd =
                monthStart.AddMonths(1).AddDays(-1);

            // =========================
            // ROLE CONDITION
            // =========================

            bool isAdminUser =
                user.RoleName == "Super Admin" ||
                user.RoleName == "SUPERADMIN" ||
                user.RoleName == "Admin" ||
                user.RoleName == "HR";

            // =========================
            // ADMIN / HR / SUPER ADMIN
            // =========================

            if (isAdminUser)
            {                
                
                dashboard.ApprovedLeaves = await _db.LeaveApply
                    .Where(x =>                       
                        x.ApprovalStatus == "Approved" &&
                        x.StartDate >= monthStart &&
                        x.StartDate <= monthEnd)
                    .SumAsync(x => (decimal?)x.Duration) ?? 0;

                // PENDING
                dashboard.PendingLeaves = await _db.LeaveApply
                    .Where(x =>                        
                        x.ApprovalStatus == "Pending" &&
                        x.StartDate >= monthStart &&
                        x.StartDate <= monthEnd)
                    .SumAsync(x => (decimal?)x.Duration) ?? 0;

                // REJECTED
                dashboard.RejectedLeaves = await _db.LeaveApply
                    .Where(x =>                        
                        x.ApprovalStatus == "Rejected" &&
                        x.StartDate >= monthStart &&
                        x.StartDate <= monthEnd)
                    .SumAsync(x => (decimal?)x.Duration) ?? 0;


                dashboard.AbsentDays = await _db.Attendance
                    .Where(x =>
                        x.ADate >= monthStart &&
                        x.ADate <= monthEnd &&
                        x.Status == "A")
                    .CountAsync();

                dashboard.WorkedDays = await _db.Attendance
                    .Where(x =>
                        x.ADate >= monthStart &&
                        x.ADate <= monthEnd &&
                        (x.Status == "P" ||
                         x.Status == "WO"))
                    .CountAsync();
            }

            // ======================================
            // TODAY ATTENDANCE DATA
            // ======================================

            if (loginEmployee != null)
            {
                var todayAttendance = await _db.Attendance
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeId == loginEmployee.Id &&
                        x.ADate.Date == DateTime.Today);

                if (todayAttendance != null)
                {
                    ViewBag.PunchIn =
                        todayAttendance.InTime.HasValue
                        ? todayAttendance.InTime.Value.ToString(@"hh\:mm")
                        : "--:--";

                    ViewBag.PunchOut =
                        todayAttendance.OutTime.HasValue
                        ? todayAttendance.OutTime.Value.ToString(@"hh\:mm")
                        : "--:--";

                    ViewBag.TotalHours =
                        todayAttendance.TotalWorkingHours.HasValue
                        ? todayAttendance.TotalWorkingHours.Value.ToString(@"hh\:mm\:ss")
                        : "00:00:00";
                }
                else
                {
                    ViewBag.PunchIn = "--:--";
                    ViewBag.PunchOut = "--:--";
                    ViewBag.TotalHours = "00:00:00";
                }
            }


            // =========================
            // NORMAL EMPLOYEE
            // =========================

            else if (loginEmployee != null)
            {
                dashboard.ApprovedLeaves = await _db.LeaveApply
                    .Where(x =>
                        x.EmployeeID == loginEmployee.Id &&
                        x.ApprovalStatus == "Approved" &&
                        x.StartDate >= monthStart &&
                        x.StartDate <= monthEnd)
                    .SumAsync(x => (decimal?)x.Duration) ?? 0;

                dashboard.RejectedLeaves = await _db.LeaveApply
                    .Where(x =>
                        x.EmployeeID == loginEmployee.Id &&
                        x.ApprovalStatus == "Rejected" &&
                        x.StartDate >= monthStart &&
                        x.StartDate <= monthEnd)
                    .SumAsync(x => (decimal?)x.Duration) ?? 0;

                dashboard.AbsentDays = await _db.Attendance
                    .Where(x =>
                        x.EmployeeId == loginEmployee.Id &&
                        x.ADate >= monthStart &&
                        x.ADate <= monthEnd &&
                        x.Status == "A")
                    .CountAsync();

                dashboard.WorkedDays = await _db.Attendance
                    .Where(x =>
                        x.EmployeeId == loginEmployee.Id &&
                        x.ADate >= monthStart &&
                        x.ADate <= monthEnd &&
                        (x.Status == "P" ||
                         x.Status == "WO"))
                    .CountAsync();
            }

            
            // =====================================================
            // LATE COMING SUMMARY
            // =====================================================

            if (loginEmployee != null)
            {
                var graceData = await _db.GracePeriods
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeId == loginEmployee.Id &&
                        x.IsActive == true);

                if (graceData != null)
                {
                    dashboard.LateMinutes =
                        graceData.LateDuration;

                    dashboard.LateDays =
                        graceData.LateDuration / 30;

                    dashboard.GraceLeft =
                        graceData.Grace;
                }
            }

            // =====================================================
            // LEAVE BALANCE
            // =====================================================

            if (loginEmployee != null)
            {
                var leaveLookup = await _db.Lookups
                    .FirstOrDefaultAsync(x =>
                        x.LookupCode == "LKP0012" &&
                        x.Status);

                if (leaveLookup != null)
                {
                    // GET LEAVE TYPES

                    var leaveTypes = await _db.LookupDetails
                        .Where(x =>
                            x.RefLookupId == leaveLookup.id &&
                            x.Status)
                        .ToListAsync();

                    // GET EMPLOYEE BALANCES

                    var balances = await _db.LeaveBalanceDetails
                        .Where(x => x.EmployeeId == loginEmployee.Id)
                        .ToListAsync();

                    // PREPARE SUMMARY

                    dashboard.LeaveSummary = leaveTypes
                        .Where(x =>
                            x.DetailName == "Sick" ||
                            x.DetailName == "Casual" ||
                            x.DetailName == "Earn")
                        .Select(type => new LeaveSummaryVM
                        {
                            LeaveTypeId = type.Id,

                            LeaveTypeName = type.DetailName,

                            Count = balances
                                .FirstOrDefault(b =>
                                    b.LeaveDetailId == type.Id)
                                ?.LeaveCount ?? 0
                        })
                        .ToList();
                }
            }

            // =====================================================
            // UPCOMING HOLIDAY
            // =====================================================

            var todayHoli = DateTime.Today;

            // ================= HOLIDAY QUERY =================

            var holidayQuery = _db.HolidayMasters
                .Where(x =>
                    x.IsActive == true &&
                    x.HolidayFromDate.Date >= todayHoli);

            // ================= ROLE CONDITION =================

            // Only normal users filtered by company/location

            if (user.RoleName != "Super Admin" &&
                user.RoleName != "HR" &&
                user.RoleName != "Admin")
            {
                holidayQuery = holidayQuery.Where(x =>
                    x.Ref_CompanyId == user.CompanyId &&
                    x.Ref_LocationId == user.Locationid);
            }

            // ================= GET UPCOMING HOLIDAY =================

            var holiday = await holidayQuery
                .OrderBy(x => x.HolidayFromDate)
                .FirstOrDefaultAsync();

            // ================= SET DASHBOARD DATA =================

            if (holiday != null)
            {
                dashboard.UpcomingHolidayDate =
                    holiday.HolidayFromDate;

                dashboard.UpcomingHolidayName =
                    holiday.HolidayTitle;
            }
            else
            {
                dashboard.UpcomingHolidayDate = null;

                dashboard.UpcomingHolidayName =
                    "No Upcoming Holiday";
            }


            // =====================================================
            // CELEBRATIONS
            // =====================================================

            // =========================
            // ROLE CHECK
            // =========================

            bool isSuperAdminCel =
                user.RoleName == "Super Admin" ||
                user.RoleName == "SUPERADMIN";

            bool isAdminHRCel =
                user.RoleName == "Admin" ||
                user.RoleName == "HR" ||
                isSuperAdmin;

            // =========================
            // FILTER EMPLOYEES
            // =========================

            IEnumerable<Employee> filteredEmployeesCel;

            // Super Admin / Admin / HR
            if (isAdminHRCel)
            {
                // See all employees
                filteredEmployeesCel = employees;
            }
            else
            {
                // Employee sees only same company & location employees

                filteredEmployeesCel = employees.Where(x =>
                    x.EmploymentDetails.CompanyId == user.CompanyId &&
                    x.EmploymentDetails.LocationId == user.Locationid);
            }

            // =========================
            // CELEBRATION LOOP
            // =========================

            foreach (var emp in filteredEmployeesCel)
            {
                // ================= BIRTHDAY =================

                if (emp.DateOfBirth != default)
                {
                    var birthday = new DateTime(
                        today.Year,
                        emp.DateOfBirth.Month,
                        emp.DateOfBirth.Day);

                    if (birthday < today)
                        birthday = birthday.AddYears(1);

                    if (birthday <= next30Days)
                    {
                        dashboard.Celebrations.Add(new CelebrationVM
                        {
                            EmployeeId = emp.Id,
                            EmployeeName = emp.GetFullName(),
                            PhotoPath = emp.EmployeePhotoPath,
                            EventType = "Birthday",
                            EventDate = birthday
                        });
                    }
                }

                // ================= ANNIVERSARY =================

                if (emp.EmploymentDetails?.DateOfJoining != null)
                {
                    var doj = emp.EmploymentDetails.DateOfJoining.Value
                        .ToDateTime(TimeOnly.MinValue);

                    var anniversary = new DateTime(
                        today.Year,
                        doj.Month,
                        doj.Day);

                    if (anniversary < today)
                        anniversary = anniversary.AddYears(1);

                    if (anniversary <= next30Days)
                    {
                        int years = anniversary.Year - doj.Year;

                        if (years > 0)
                        {
                            dashboard.Celebrations.Add(new CelebrationVM
                            {
                                EmployeeId = emp.Id,
                                EmployeeName = emp.GetFullName(),
                                PhotoPath = emp.EmployeePhotoPath,
                                EventType = "Anniversary",
                                EventDate = anniversary,
                                YearsCompleted = years
                            });
                        }
                    }
                }
            }

            // =========================
            // EVENT FILTER
            // =========================

            if (!string.IsNullOrEmpty(eventFilter))
            {
                dashboard.Celebrations = dashboard.Celebrations
                    .Where(x => x.EventType == eventFilter)
                    .ToList();
            }

            // =====================================================
            // UPCOMING HOLIDAY
            // =====================================================

            //var holiday = await _db.HolidayMasters
            //    .Where(x =>
            //        x.IsActive &&
            //        x.Ref_CompanyId == user.CompanyId &&
            //        x.Ref_LocationId == user.Locationid &&
            //        x.HolidayFromDate >= today)
            //    .OrderBy(x => x.HolidayFromDate)
            //    .FirstOrDefaultAsync();

            //if (holiday != null)
            //{
            //    dashboard.UpcomingHolidayDate =
            //        holiday.HolidayFromDate;

            //    dashboard.UpcomingHolidayName =
            //        holiday.HolidayTitle;
            //}

            // =====================================================
            // EMPLOYEE STATUS
            // =====================================================

            foreach (var emp in employees.Take(10))
            {
                string status = "Absent";

                var att = await _db.Attendance
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeId == emp.Id &&
                        x.ADate == today);

                if (att != null)
                {
                    status = att.Status switch
                    {
                        "P" => "Present",
                        "WFH" => "WFH",
                        "OD" => "OD",
                        "L" => "Late",
                        "WO" => "Week Off",
                        _ => "Absent"
                    };
                }

                var leave = await _db.LeaveApply
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeID == emp.Id &&
                        x.StartDate <= today &&
                        x.EndDate >= today &&
                        x.ApprovalStatus == "Approved");

                if (leave != null)
                    status = "Leave";

                dashboard.EmployeeStatuses.Add(new EmployeeStatusVM
                {
                    Name = emp.FirstName + " " + emp.LastName,
                    Photo = emp.EmployeePhotoPath,
                    Status = status
                });
            }


            dashboard.SelectedEventFilter = eventFilter;

            // =====================================================
            // ATTENDANCE CALENDAR
            // =====================================================
            if (loginEmployee != null)
            {
                var calStart = new DateTime(monthStart.Year, monthStart.Month, 1);
                var calEnd = new DateTime(monthStart.Year, monthStart.Month,
                    DateTime.DaysInMonth(monthStart.Year, monthStart.Month));

                var calAttendance = await _db.Attendance
                    .Where(x => x.EmployeeId == loginEmployee.Id &&
                                x.ADate >= calStart && x.ADate <= calEnd)
                    .ToListAsync();

                var calLeaves = await _db.LeaveApply
                    .Where(x => x.EmployeeID == loginEmployee.Id &&
                                x.ApprovalStatus == "Approved" &&
                                x.StartDate <= calEnd && x.EndDate >= calStart)
                    .ToListAsync();

                var calHolidays = await _db.HolidayMasters
                    .Where(x => x.IsActive == true &&
                                x.HolidayFromDate >= calStart &&
                                x.HolidayFromDate <= calEnd)
                    .ToListAsync();

                for (var d = calStart; d <= calEnd; d = d.AddDays(1))
                {
                    var key = d.ToString("yyyy-MM-dd");
                    // Weekend
                    if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday)
                    { dashboard.AttendanceCalendar[key] = "Weekend"; continue; }
                    // Holiday
                    if (calHolidays.Any(h => h.HolidayFromDate.Date == d.Date))
                    { dashboard.AttendanceCalendar[key] = "Holiday"; continue; }
                    // Leave
                    if (calLeaves.Any(l => l.StartDate.Date <= d.Date && l.EndDate.Date >= d.Date))
                    { dashboard.AttendanceCalendar[key] = "Leave"; continue; }
                    // Attendance status
                    var att = calAttendance.FirstOrDefault(a => a.ADate.Date == d.Date);
                    if (att != null)
                    {
                        if (att.Status == "A") dashboard.AttendanceCalendar[key] = "Absent";
                        else if (att.Status == "L") dashboard.AttendanceCalendar[key] = "Late";
                        else if (att.Status == "WFH") dashboard.AttendanceCalendar[key] = "WFH";
                        else dashboard.AttendanceCalendar[key] = "Working";
                    }
                    else if (d.Date < DateTime.Today)
                    {
                        dashboard.AttendanceCalendar[key] = "Absent";
                    }
                }
            }

            return View(dashboard);
        }



        [HttpPost]
        public async Task<IActionResult> SendWishes(
            [FromBody] List<CelebrationVM> model)
        {
            if (model == null || !model.Any())
                return Json(new
                {
                    success = false,
                    message = "No employee selected."
                });

            var currentUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            var currentUserName =
                User.FindFirstValue(ClaimTypes.Name);

            foreach (var item in model)
            {
                bool alreadySent =
                    await _db.Notifications.AnyAsync(x =>
                        x.EmployeeId == item.EmployeeId.ToString() &&
                        x.ActionType == item.EventType &&
                        x.ChangedByUserId == currentUserId &&
                        x.CreatedOn.Date == DateTime.Today);

                if (alreadySent)
                    continue;

                string title = item.EventType == "Anniversary"
                    ? "🎉 Work Anniversary Wish"
                    : "🎂 Birthday Wish";

                string message = item.EventType == "Anniversary"
                    ? $"Congratulations on completing {item.YearsCompleted ?? 0} years!"
                    : "Wishing you a very Happy Birthday!";

                _db.Notifications.Add(new Notification
                {
                    Title = title,
                    Message = message,
                    EmployeeId = item.EmployeeId.ToString(),
                    EmployeeName = item.EmployeeName,
                    CreatedOn = DateTime.Now,
                    IsRead = false,
                    ActionType = item.EventType,
                    ChangedByUserId = currentUserId,
                    ChangedByUserName = currentUserName
                });
            }

            await _db.SaveChangesAsync();

            return Json(new { success = true });
        }

        // =====================================================
        // PUNCH IN
        // =====================================================
        [HttpPost]
        public async Task<IActionResult> PunchIn()
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null) return Json(new { success = false, message = "Not logged in" });

            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var employee = await _db.Employees
                .FirstOrDefaultAsync(x => x.EmployeeCode == user.Username && x.Status == "Active");
            if (employee == null) return Json(new { success = false, message = "Employee not found" });

            var today = DateTime.Today;
            var now = TimeOnly.FromDateTime(DateTime.Now);

            var existing = await _db.Attendance
                .FirstOrDefaultAsync(x => x.EmployeeId == employee.Id && x.ADate.Date == today);

            if (existing != null && existing.InTime.HasValue)
                return Json(new { success = false, message = "Already punched in at " + existing.InTime.Value.ToString("hh:mm tt") });

            if (existing != null)
            {
                existing.InTime = now;
                existing.Status = "P";
                existing.ModifiedBy = userId;
                existing.ModifiedDate = DateTime.Now;
            }
            else
            {
                _db.Attendance.Add(new Attendance
                {
                    EmployeeId = employee.Id,
                    ADate = today,
                    Status = "P",
                    InTime = now,
                    CreatedBy = userId.Value,
                    CreatedDate = DateTime.Now
                });
            }

            await _db.SaveChangesAsync();
            return Json(new { success = true, time = now.ToString("hh:mm tt") });
        }

        // =====================================================
        // PUNCH OUT
        // =====================================================
        [HttpPost]
        public async Task<IActionResult> PunchOut()
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null) return Json(new { success = false, message = "Not logged in" });

            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var employee = await _db.Employees
                .FirstOrDefaultAsync(x => x.EmployeeCode == user.Username && x.Status == "Active");
            if (employee == null) return Json(new { success = false, message = "Employee not found" });

            var today = DateTime.Today;
            var now = TimeOnly.FromDateTime(DateTime.Now);

            var existing = await _db.Attendance
                .FirstOrDefaultAsync(x => x.EmployeeId == employee.Id && x.ADate.Date == today);

            if (existing == null || !existing.InTime.HasValue)
                return Json(new { success = false, message = "Please punch in first" });

            if (existing.OutTime.HasValue)
                return Json(new { success = false, message = "Already punched out at " + existing.OutTime.Value.ToString("hh:mm tt") });

            existing.OutTime = now;
            existing.ModifiedBy = userId;
            existing.ModifiedDate = DateTime.Now;

            // Calculate total working hours
            var inSpan = existing.InTime.Value.ToTimeSpan();
            var outSpan = now.ToTimeSpan();
            if (outSpan > inSpan)
            {
                var diff = outSpan - inSpan;
                existing.TotalWorkingHours = TimeOnly.FromTimeSpan(diff);
            }

            await _db.SaveChangesAsync();
            return Json(new { success = true, time = now.ToString("hh:mm tt"), totalHours = existing.TotalWorkingHours?.ToString(@"hh\:mm") ?? "00:00" });
        }

        // =====================================================
        // GET PUNCH STATUS (for live timer)
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> GetPunchStatus()
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null) return Json(new { punchedIn = false });

            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return Json(new { punchedIn = false });

            var employee = await _db.Employees
                .FirstOrDefaultAsync(x => x.EmployeeCode == user.Username && x.Status == "Active");
            if (employee == null) return Json(new { punchedIn = false });

            var att = await _db.Attendance
                .FirstOrDefaultAsync(x => x.EmployeeId == employee.Id && x.ADate.Date == DateTime.Today);

            return Json(new {
                punchedIn  = att?.InTime.HasValue ?? false,
                punchedOut = att?.OutTime.HasValue ?? false,
                inTime     = att?.InTime?.ToString("hh:mm tt") ?? "--:--",
                outTime    = att?.OutTime?.ToString("hh:mm tt") ?? "--:--",
                totalHours = att?.TotalWorkingHours?.ToString(@"hh\:mm\:ss") ?? "00:00:00"
            });
        }
        // =====================================================
        // GLOBAL ERROR HANDLER (404)
        // =====================================================
        [AllowAnonymous]
        [Route("Home/Error")]
        public IActionResult Error(int? statusCode = null)
        {
            if (statusCode.HasValue && statusCode.Value == 404)
            {
                return View("NotFound");
            }
            return View("Error");
        }
    }
}



//using HRMS2.Data;
//using HRMS2.Models;
//using HRMS2.ViewModels;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using System.Diagnostics;
//using System.Security.Claims;

//namespace HRMS2.Controllers
//{
//    [Authorize(Roles = "Employee,Supervisor,HOD,HR,HR Manager,Admin,Super Admin")]
//    public class HomeController : Controller
//    {
//        private readonly HRMSDbContext _db;
//        public HomeController(HRMSDbContext db)
//        {
//            _db = db;
//        }

//        //public IActionResult Index()
//        //{
//        //    return View();
//        //}
//        public async Task<IActionResult> Index(int? month, int? year, string? eventFilter, DateTime? holidayDate)
//        {
//            var userId = HttpContext.Session.GetInt32("UserID");

//            if (userId == null)
//                return View(new SelfDashboardVM());

//            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);

//            if (user == null)
//                return View(new SelfDashboardVM());

//            var empCode = user.Username; // Logged in employee code

//            int selectedMonth = month ?? DateTime.Today.Month;
//            int selectedYear = year ?? DateTime.Today.Year;

//            DateTime monthStart = new DateTime(selectedYear, selectedMonth, 1);
//            DateTime monthEnd = monthStart.AddMonths(1).AddDays(-1);

//            DateTime yearStart = new DateTime(selectedYear, 1, 1);
//            DateTime yearEnd = new DateTime(selectedYear, 12, 31);

//            DateTime leaveMonthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
//            DateTime leaveMonthEnd = leaveMonthStart.AddMonths(1).AddDays(-1);

//            var dashboard = new SelfDashboardVM
//            {
//                SelectedMonth = selectedMonth,
//                SelectedYear = selectedYear,
//                LeaveSummary = new List<LeaveSummaryVM>()
//            };

//            // =====================================================
//            // 🎉 CELEBRATIONS
//            // =====================================================

//            DateTime today = DateTime.Today;
//            DateTime next30Days = today.AddDays(30);

//            var employees = await _db.Employees
//                .Include(e => e.EmploymentDetails)
//                .Where(e => e.Status == "Active"
//                         && e.EmploymentDetails.CompanyId == user.CompanyId
//                         && e.EmploymentDetails.LocationId == user.Locationid)
//                .ToListAsync();

//            dashboard.Celebrations = new List<CelebrationVM>();

//            foreach (var emp in employees)
//            {
//                if (emp.DateOfBirth != default)
//                {
//                    var birthday = new DateTime(today.Year, emp.DateOfBirth.Month, emp.DateOfBirth.Day);

//                    if (birthday < today)
//                        birthday = birthday.AddYears(1);

//                    if (birthday <= next30Days)
//                    {
//                        dashboard.Celebrations.Add(new CelebrationVM
//                        {
//                            EmployeeId = emp.Id,
//                            EmployeeName = emp.GetFullName(),
//                            PhotoPath = emp.EmployeePhotoPath,
//                            EventType = "Birthday",
//                            EventDate = birthday
//                        });
//                    }
//                }

//                if (emp.EmploymentDetails?.DateOfJoining != null)
//                {
//                    var doj = emp.EmploymentDetails.DateOfJoining.Value.ToDateTime(TimeOnly.MinValue);
//                    var anniversary = new DateTime(today.Year, doj.Month, doj.Day);

//                    if (anniversary < today)
//                        anniversary = anniversary.AddYears(1);

//                    if (anniversary <= next30Days)
//                    {
//                        int years = anniversary.Year - doj.Year;

//                        if (years > 0)
//                        {
//                            dashboard.Celebrations.Add(new CelebrationVM
//                            {
//                                EmployeeId = emp.Id,
//                                EmployeeName = emp.GetFullName(),
//                                PhotoPath = emp.EmployeePhotoPath,
//                                EventType = "Anniversary",
//                                EventDate = anniversary,
//                                YearsCompleted = years
//                            });
//                        }
//                    }
//                }
//            }

//            if (!string.IsNullOrEmpty(eventFilter))
//            {
//                dashboard.Celebrations = dashboard.Celebrations
//                    .Where(x => x.EventType == eventFilter)
//                    .ToList();
//            }

//            // =====================================================
//            // 🔔 WEEKLY NOTIFICATIONS
//            // =====================================================

//            DateTime weekStart = today.AddDays(-(int)today.DayOfWeek);
//            DateTime weekEnd = weekStart.AddDays(6);

//            dashboard.Notifications = await _db.LeaveApply
//                .Where(l => l.EmployeeID.ToString() == empCode
//                         && l.StartDate >= weekStart
//                         && l.StartDate <= weekEnd
//                         && (l.ApprovalStatus == "Approved" || l.ApprovalStatus == "Pending"))
//                .OrderByDescending(x => x.StartDate)
//                .Select(x => new NotificationVM
//                {
//                    EmployeeName = x.EmployeeName,
//                    EmployeeCode = x.EmployeeID.ToString(),
//                    LeaveType = x.DayType,
//                    Status = x.ApprovalStatus,
//                    StartDate = x.StartDate
//                })
//                .ToListAsync();

//            // =====================================================
//            // 🎉 UPCOMING HOLIDAY
//            // =====================================================

//            HolidayMaster? selectedHoliday;

//            if (holidayDate.HasValue)
//            {
//                selectedHoliday = await _db.HolidayMasters
//                    .Where(h => h.IsActive
//                             && h.Ref_CompanyId == user.CompanyId
//                             && h.Ref_LocationId == user.Locationid
//                             && h.HolidayFromDate == holidayDate.Value)
//                    .FirstOrDefaultAsync();
//            }
//            else
//            {
//                selectedHoliday = await _db.HolidayMasters
//                    .Where(h => h.IsActive
//                             && h.Ref_CompanyId == user.CompanyId
//                             && h.Ref_LocationId == user.Locationid
//                             && h.HolidayFromDate >= today)
//                    .OrderBy(h => h.HolidayFromDate)
//                    .FirstOrDefaultAsync();
//            }

//            if (selectedHoliday != null)
//            {
//                dashboard.UpcomingHolidayDate = selectedHoliday.HolidayFromDate;
//                dashboard.UpcomingHolidayName = selectedHoliday.HolidayTitle;
//            }

//            // =====================================================
//            // 📊 MONTHLY LEAVE COUNTS
//            // =====================================================

//            var employee = await _db.Employees
//                .FirstOrDefaultAsync(e => e.EmployeeCode == empCode);
//            if (employee != null)
//            {
//                dashboard.ApprovedLeaves = await _db.LeaveApply
//                    .Where(l => l.EmployeeID == employee.Id
//                             && l.ApprovalStatus == "Approved"
//                             && l.StartDate >= leaveMonthStart
//                             && l.StartDate <= leaveMonthEnd)
//                    .SumAsync(x => (decimal?)x.Duration) ?? 0;

//                dashboard.RejectedLeaves = await _db.LeaveApply
//                    .Where(l => l.EmployeeID == employee.Id
//                             && l.ApprovalStatus == "Rejected"
//                             && l.StartDate >= leaveMonthStart
//                             && l.StartDate <= leaveMonthEnd)
//                    .SumAsync(x => (decimal?)x.Duration) ?? 0;

//                dashboard.AbsentDays = await _db.Attendance
//                    .Where(a => a.Employee.EmployeeCode == empCode
//                             && a.ADate >= leaveMonthStart
//                             && a.ADate <= leaveMonthEnd
//                             && a.Status == "A")
//                    .CountAsync();

//                dashboard.WorkedDays = await _db.Attendance
//                    .Where(a => a.Employee.EmployeeCode == empCode
//                             && a.ADate >= leaveMonthStart
//                             && a.ADate <= leaveMonthEnd
//                             && (a.Status == "P" || a.Status == "WO"))
//                    .CountAsync();
//            }

//            // =====================================================
//            // 📊 ATTENDANCE SUMMARY
//            // =====================================================

//            var attendanceQuery = _db.Attendance
//                .Where(a => a.Employee.EmployeeCode == empCode);

//            if (month.HasValue)
//                attendanceQuery = attendanceQuery.Where(a => a.ADate >= monthStart && a.ADate <= monthEnd);
//            else
//                attendanceQuery = attendanceQuery.Where(a => a.ADate >= yearStart && a.ADate <= yearEnd);

//            var attendanceSummary = await attendanceQuery
//                .GroupBy(x => x.Status)
//                .Select(g => new { Status = g.Key, Count = g.Count() })
//                .ToListAsync();

//            dashboard.LeaveSummary.Add(new LeaveSummaryVM
//            {
//                LeaveTypeName = "On Time",
//                Count = attendanceSummary.FirstOrDefault(x => x.Status == "P")?.Count ?? 0
//            });

//            dashboard.LeaveSummary.Add(new LeaveSummaryVM
//            {
//                LeaveTypeName = "Late",
//                Count = attendanceSummary.FirstOrDefault(x => x.Status == "L")?.Count ?? 0
//            });

//            dashboard.LeaveSummary.Add(new LeaveSummaryVM
//            {
//                LeaveTypeName = "Work From Home",
//                Count = attendanceSummary.FirstOrDefault(x => x.Status == "WFH")?.Count ?? 0
//            });

//            // =====================================================
//            // 📋 LEAVE Balance
//            // =====================================================

//            var leaveLookup = await _db.Lookups
//                .FirstOrDefaultAsync(x => x.LookupCode == "LKP0012" && x.Status);



//            if (leaveLookup != null && employee != null)
//            {
//                var leaveTypes = await _db.LookupDetails
//                    .Where(x => x.RefLookupId == leaveLookup.id && x.Status)
//                    .ToListAsync();

//                var balances = await _db.LeaveBalanceDetails
//                    .Where(lb => lb.EmployeeId == employee.Id)
//                    .ToListAsync();

//                var result = leaveTypes
//                    .Where(type => type.DetailName == "Sick" || type.DetailName == "Casual" || type.DetailName == "Earn")
//                    .Select(type => new LeaveSummaryVM
//                    {
//                        LeaveTypeId = type.Id,
//                        LeaveTypeName = type.DetailName,
//                        Count = balances
//                                    .FirstOrDefault(b => b.LeaveDetailId == type.Id)
//                                    ?.LeaveCount ?? 0
//                    })
//                    .ToList();

//                dashboard.LeaveSummary.AddRange(result);
//            }

//            dashboard.SelectedEventFilter = eventFilter;

//            return View(dashboard);
//        }

//        [HttpPost]
//        public async Task<IActionResult> SendWishes([FromBody] List<CelebrationVM> model)
//        {
//            if (model == null || !model.Any())
//                return Json(new { success = false, message = "No employee selected." });

//            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
//            var currentUserName = User.FindFirstValue(ClaimTypes.Name);

//            if (string.IsNullOrEmpty(currentUserId))
//                return Json(new { success = false, message = "User not authenticated." });

//            foreach (var item in model)
//            {
//                var alreadySent = await _db.Notifications.AnyAsync(x =>
//                    x.EmployeeId == item.EmployeeId.ToString() &&
//                    x.ActionType == item.EventType &&
//                    x.ChangedByUserId == currentUserId &&
//                    x.CreatedOn.Date == DateTime.Today);

//                if (alreadySent)
//                    continue;

//                string title = "";
//                string message = "";

//                if (item.EventType == "Anniversary")
//                {
//                    title = "🎉 Work Anniversary Wish";
//                    message = $"Congratulations on completing {item.YearsCompleted ?? 0} years!";
//                }
//                else
//                {
//                    title = "🎂 Birthday Wish";
//                    message = "Wishing you a very Happy Birthday!";
//                }

//                var notification = new Notification
//                {
//                    Title = title,
//                    Message = message,
//                    EmployeeId = item.EmployeeId.ToString(),
//                    EmployeeName = item.EmployeeName,
//                    CreatedOn = DateTime.Now,
//                    IsRead = false,
//                    ActionType = item.EventType,
//                    ChangedByUserId = currentUserId,
//                    ChangedByUserName = currentUserName,
//                };

//                _db.Notifications.Add(notification);
//            }

//            await _db.SaveChangesAsync();

//            return Json(new { success = true });
//        }
//    }

//}
