using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    [Authorize]
    public class HRDashboardController : Controller
    {
        private readonly HRMSDbContext _db;

        public HRDashboardController(HRMSDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Dashboard(

            string leaveFilter = "Weekly",
            DateTime? leaveDate = null,

            string attendanceFilter = "Weekly",
            DateTime? attendanceDate = null,

            string recruitmentFilter = "Weekly",
            DateTime? recruitmentDate = null,

            string overviewFilter = "Weekly",
            DateTime? overviewDate = null
        )
        {
            var userId = HttpContext.Session.GetInt32("UserID");

            if (userId == null)
                return RedirectToAction("Login", "Login");

            var user = await _db.Users
                .FirstOrDefaultAsync(x => x.Id == userId);

            if (user == null)
                return RedirectToAction("Login", "Login");

            var model = new HRDashboardVM();

            // =====================================================
            // FILTER DATE LOGIC
            // =====================================================

            // LEAVE

            DateTime leaveToday =
                leaveDate ?? DateTime.Today;

            DateTime leaveFromDate = leaveToday;
            DateTime leaveToDate = leaveToday;

            switch (leaveFilter)
            {
                case "Weekly":

                    leaveFromDate = leaveToday.AddDays(-6);
                    leaveToDate = leaveToday;

                    break;

                case "Monthly":

                    leaveFromDate =
                        new DateTime(
                            leaveToday.Year,
                            leaveToday.Month,
                            1);

                    leaveToDate =
                        leaveFromDate
                        .AddMonths(1)
                        .AddDays(-1);

                    break;

                default:

                    leaveFromDate = leaveToday.Date;
                    leaveToDate = leaveToday.Date;

                    break;
            }

            // ATTENDANCE

            DateTime attendanceToday =
                attendanceDate ?? DateTime.Today;

            DateTime attendanceFromDate =
                attendanceToday;

            DateTime attendanceToDate =
                attendanceToday;

            switch (attendanceFilter)
            {
                case "Weekly":

                    attendanceFromDate =
                        attendanceToday.AddDays(-6);

                    attendanceToDate =
                        attendanceToday;

                    break;

                case "Monthly":

                    attendanceFromDate =
                        new DateTime(
                            attendanceToday.Year,
                            attendanceToday.Month,
                            1);

                    attendanceToDate =
                        attendanceFromDate
                        .AddMonths(1)
                        .AddDays(-1);

                    break;

                default:

                    attendanceFromDate =
                        attendanceToday.Date;

                    attendanceToDate =
                        attendanceToday.Date;

                    break;
            }

            // RECRUITMENT

            DateTime recruitmentToday =
                recruitmentDate ?? DateTime.Today;

            DateTime recruitmentFromDate =
                recruitmentToday;

            DateTime recruitmentToDate =
                recruitmentToday;

            switch (recruitmentFilter)
            {
                case "Weekly":

                    recruitmentFromDate =
                        recruitmentToday.AddDays(-6);

                    recruitmentToDate =
                        recruitmentToday;

                    break;

                case "Monthly":

                    recruitmentFromDate =
                        new DateTime(
                            recruitmentToday.Year,
                            recruitmentToday.Month,
                            1);

                    recruitmentToDate =
                        recruitmentFromDate
                        .AddMonths(1)
                        .AddDays(-1);

                    break;

                default:

                    recruitmentFromDate =
                        recruitmentToday.Date;

                    recruitmentToDate =
                        recruitmentToday.Date;

                    break;
            }

            // OVERVIEW

            DateTime overviewToday =
                overviewDate ?? DateTime.Today;

            DateTime overviewFromDate =
                overviewToday;

            DateTime overviewToDate =
                overviewToday;

            switch (overviewFilter)
            {
                case "Weekly":

                    overviewFromDate =
                        overviewToday.AddDays(-6);

                    overviewToDate =
                        overviewToday;

                    break;

                case "Monthly":

                    overviewFromDate =
                        new DateTime(
                            overviewToday.Year,
                            overviewToday.Month,
                            1);

                    overviewToDate =
                        overviewFromDate
                        .AddMonths(1)
                        .AddDays(-1);

                    break;

                default:

                    overviewFromDate =
                        overviewToday.Date;

                    overviewToDate =
                        overviewToday.Date;

                    break;
            }

            // =====================================================
            // EMPLOYEE QUERY
            // =====================================================

            IQueryable<Employee> employeesQuery = _db.Employees
                .Include(e => e.EmploymentDetails)
                .Where(e => e.Status == "Active");

            if (user.RoleName == "HR")
            {
                employeesQuery = employeesQuery
                    .Where(e =>
                        e.EmploymentDetails != null &&
                        e.EmploymentDetails.CompanyId == user.CompanyId);

                if (user.Locationid.HasValue)
                {
                    employeesQuery = employeesQuery
                        .Where(e =>
                            e.EmploymentDetails != null &&
                            e.EmploymentDetails.LocationId == user.Locationid);
                }
            }

            var employees = await employeesQuery.ToListAsync();

            var employeeIds =
                employees.Select(e => e.Id).ToList();

            // =====================================================
            // OVERVIEW DATA
            // =====================================================

            model.TotalEmployees = employees.Count;

            model.ActiveEmployees = await _db.Employees
                .CountAsync(x => x.Status == "Active");

            model.InActiveEmployees = await _db.Employees
                .CountAsync(x => x.Status == "Inactive");

            model.PermanentEmployees = employees.Count(e =>
                e.EmploymentDetails != null &&
                e.EmploymentDetails.EmploymentType != null &&
                e.EmploymentDetails.EmploymentType.ToLower() == "permanent");

            model.ContractEmployees = employees.Count(e =>
                e.EmploymentDetails != null &&
                e.EmploymentDetails.EmploymentType != null &&
                e.EmploymentDetails.EmploymentType.ToLower() == "contract");

            var last30Days =
                DateOnly.FromDateTime(
                    overviewToday.AddDays(-30));

            model.NewJoinees = employees.Count(e =>
                e.EmploymentDetails != null &&
                e.EmploymentDetails.DateOfJoining.HasValue &&
                e.EmploymentDetails.DateOfJoining.Value >= last30Days);

            // =====================================================
            // ATTENDANCE
            // =====================================================

            model.TodayPresent = await _db.Attendance
                .Where(a =>
                    employeeIds.Contains(a.EmployeeId) &&
                    a.ADate.Date >= attendanceFromDate.Date &&
                    a.ADate.Date <= attendanceToDate.Date &&
                    a.Status == "P")
                .CountAsync();

            model.TodayAbsent = await _db.Attendance
                .Where(a =>
                    employeeIds.Contains(a.EmployeeId) &&
                    a.ADate.Date >= attendanceFromDate.Date &&
                    a.ADate.Date <= attendanceToDate.Date &&
                    a.Status == "A")
                .CountAsync();

            model.WeekOff = await _db.Attendance
                .Where(a =>
                    employeeIds.Contains(a.EmployeeId) &&
                    a.ADate.Date >= attendanceFromDate.Date &&
                    a.ADate.Date <= attendanceToDate.Date &&
                    a.Status == "WO")
                .CountAsync();

            model.Holiday = await _db.Attendance
                .Where(a =>
                    employeeIds.Contains(a.EmployeeId) &&
                    a.ADate.Date >= attendanceFromDate.Date &&
                    a.ADate.Date <= attendanceToDate.Date &&
                    a.Status == "H")
                .CountAsync();

            // =====================================================
            // ATTENDANCE LIST
            // =====================================================

            model.TodayAttendanceList = await (
                from a in _db.Attendance

                join e in _db.Employees
                    on a.EmployeeId equals e.Id

                where employeeIds.Contains(a.EmployeeId)

                      && a.ADate.Date >= attendanceFromDate.Date
                      && a.ADate.Date <= attendanceToDate.Date

                select new TodayAttendanceVM
                {
                    EmpCode = e.EmployeeCode,
                    EmpName = e.FirstName + " " + e.LastName,
                    Status = a.Status
                }

            ).ToListAsync();

            // =====================================================
            // WEEKLY ATTENDANCE GRAPH
            // =====================================================

            // =====================================================
            // ATTENDANCE GRAPH
            // =====================================================

            model.WeeklyAttendance =
                new List<AttendanceFilterVM>();

            List<DateTime> graphDates =
                new List<DateTime>();

            // ======================================
            // WEEKLY FILTER
            // ======================================

            if (attendanceFilter == "Weekly")
            {
                graphDates = Enumerable.Range(0, 7)

                    .Select(i =>
                        attendanceToday.AddDays(-6 + i))

                    .ToList();
            }

            // ======================================
            // MONTHLY FILTER
            // ======================================

            else if (attendanceFilter == "Monthly")
            {
                int daysInMonth =
                    DateTime.DaysInMonth(
                        attendanceToday.Year,
                        attendanceToday.Month);

                graphDates = Enumerable.Range(1, daysInMonth)

                    .Select(day =>
                        new DateTime(
                            attendanceToday.Year,
                            attendanceToday.Month,
                            day))

                    .ToList();
            }

            // ======================================
            // DAILY FILTER
            // ======================================

            else
            {
                graphDates.Add(attendanceToday.Date);
            }

            // ======================================
            // GRAPH DATA LOOP
            // ======================================

            foreach (var date in graphDates)
            {
                var data = await _db.Attendance

                    .Where(a =>

                        employeeIds.Contains(a.EmployeeId)

                        && a.ADate.Date == date.Date)

                    .GroupBy(a => a.Status)

                    .Select(g => new
                    {
                        Status = g.Key,
                        Count = g.Count()
                    })

                    .ToListAsync();

                model.WeeklyAttendance.Add(
                    new AttendanceFilterVM
                    {
                        // ======================================
                        // DAY NAME
                        // ======================================

                        DayName = attendanceFilter == "Monthly"
                            ? date.Day.ToString()
                            : date.ToString("ddd"),

                        // ======================================
                        // PRESENT
                        // ======================================

                        Present = data
                            .FirstOrDefault(x => x.Status == "P")
                            ?.Count ?? 0,

                        // ======================================
                        // ABSENT
                        // ======================================

                        Absent = data
                            .FirstOrDefault(x => x.Status == "A")
                            ?.Count ?? 0,

                        // ======================================
                        // WEEK OFF
                        // ======================================

                        WeekOff = data
                            .FirstOrDefault(x => x.Status == "WO")
                            ?.Count ?? 0,

                        // ======================================
                        // HOLIDAY
                        // ======================================

                        Holiday = data
                            .FirstOrDefault(x => x.Status == "H")
                            ?.Count ?? 0
                    });
            }

            // =====================================================
            // TOTAL COUNTS
            // =====================================================

            model.TotalP =
                model.WeeklyAttendance.Sum(x => x.Present);

            model.TotalA =
                model.WeeklyAttendance.Sum(x => x.Absent);

            model.TotalWO =
                model.WeeklyAttendance.Sum(x => x.WeekOff);

            model.TotalH =
                model.WeeklyAttendance.Sum(x => x.Holiday);

            //model.WeeklyAttendance =
            //    new List<AttendanceFilterVM>();

            //var last7Days =
            //    Enumerable.Range(0, 7)
            //    .Select(i =>
            //        attendanceToday.AddDays(-6 + i))
            //    .ToList();

            //foreach (var date in last7Days)
            //{
            //    var data = await _db.Attendance

            //        .Where(a =>
            //            employeeIds.Contains(a.EmployeeId)
            //            && a.ADate.Date == date.Date)

            //        .GroupBy(a => a.Status)

            //        .Select(g => new
            //        {
            //            Status = g.Key,
            //            Count = g.Count()
            //        })

            //        .ToListAsync();

            //    model.WeeklyAttendance.Add(
            //        new AttendanceFilterVM
            //        {
            //            DayName = date.ToString("ddd"),

            //            Present = data
            //                .FirstOrDefault(x => x.Status == "P")?.Count ?? 0,

            //            Absent = data
            //                .FirstOrDefault(x => x.Status == "A")?.Count ?? 0,

            //            WeekOff = data
            //                .FirstOrDefault(x => x.Status == "WO")?.Count ?? 0,

            //            Holiday = data
            //                .FirstOrDefault(x => x.Status == "H")?.Count ?? 0
            //        });
            //}

            // =====================================================
            // PAYROLL
            // =====================================================

            model.TotalPayroll = await _db.PayrollSalaryDetails
                .Where(p =>
                    employeeIds.Contains(p.EmployeeId))
                .SumAsync(p => (decimal?)p.Amount) ?? 0;

            // =====================================================
            // PENDING APPROVALS
            // =====================================================

            var currentDate = DateTime.Today;

            model.PendingApprovals = await (

                from l in _db.LeaveApply

                join lt in _db.LookupDetails
                    on l.LeaveTypeID equals lt.Id

                where l.ApprovalStatus == "Pending"
                      && l.EndDate.Date >= currentDate.Date

                orderby l.StartDate ascending

                select new LeaveApply
                {
                    id = l.id,
                    EmployeeID = l.EmployeeID,
                    EmployeeName = l.EmployeeName,
                    DepartmentID = l.DepartmentID,
                    LeaveTypeID = l.LeaveTypeID,
                    StartDate = l.StartDate,
                    EndDate = l.EndDate,
                    Duration = l.Duration,
                    Reason = l.Reason,
                    ApprovalStatus = l.ApprovalStatus,
                    ApproverRemarks = lt.DetailName
                }

            ).Take(10).ToListAsync();

            // =====================================================
            // RECRUITMENT
            // =====================================================

            model.TotalApplications =
                await _db.ResumeBanks

                .Where(x =>
                    x.CreatedDate.Value.Date >= recruitmentFromDate.Date
                    && x.CreatedDate.Value.Date <= recruitmentToDate.Date)

                .CountAsync();

            model.TotalApplicants =
                model.TotalApplications;

            model.TotalScreening =
                await _db.InterviewEvaluations

                .Where(x =>
                    x.CreatedDate.Value.Date >= recruitmentFromDate.Date
                    && x.CreatedDate.Value.Date <= recruitmentToDate.Date)

                .CountAsync(x =>
                    x.Recommended == "Hold");

            model.TotalInterview =
                await _db.InterviewEvaluations

                .Where(x =>
                    x.CreatedDate.Value.Date >= recruitmentFromDate.Date
                    && x.CreatedDate.Value.Date <= recruitmentToDate.Date)

                .CountAsync(x =>
                    x.Recommended == "Selected"
                    || x.Recommended == "Hold");

            model.TotalHiredRecruitment =
                await _db.InterviewEvaluations

                .Where(x =>
                    x.CreatedDate.Value.Date >= recruitmentFromDate.Date
                    && x.CreatedDate.Value.Date <= recruitmentToDate.Date)

                .CountAsync(x =>
                    x.Recommended == "Selected");

            model.TotalHired =
                model.TotalHiredRecruitment;

            model.TotalVacancies =
                await _db.JobVacancyRequests

                .Where(x =>
                    x.CreatedDate.Value.Date >= recruitmentFromDate.Date
                    && x.CreatedDate.Value.Date <= recruitmentToDate.Date)

                .SumAsync(x => (int?)x.NoOfVacancies) ?? 0;

            model.TotalRecruitmentPlans =
                await _db.RecruitmentPlans

                .Where(x =>
                   x.CreatedDate.Value.Date >= recruitmentFromDate.Date
                    && x.CreatedDate.Value.Date <= recruitmentToDate.Date)

                .CountAsync();

            // =====================================================
            // RECRUITMENT PERCENTAGES
            // =====================================================

            var totalStages =
                model.TotalApplications +
                model.TotalScreening +
                model.TotalInterview +
                model.TotalHiredRecruitment;

            if (totalStages > 0)
            {
                model.ApplicationsPercent =
                    Math.Round(
                        ((decimal)model.TotalApplications / totalStages) * 100, 2);

                model.ScreeningPercent =
                    Math.Round(
                        ((decimal)model.TotalScreening / totalStages) * 100, 2);

                model.InterviewPercent =
                    Math.Round(
                        ((decimal)model.TotalInterview / totalStages) * 100, 2);

                model.HiredPercent =
                    Math.Round(
                        ((decimal)model.TotalHiredRecruitment / totalStages) * 100, 2);
            }

            // =====================================================
            // LEAVE DISTRIBUTION
            // =====================================================

            model.LeaveTypeSummary = await (

                from l in _db.LeaveApply

                join lt in _db.LookupDetails
                    on l.LeaveTypeID equals lt.Id

                where
                    (l.ApprovalStatus == "Approved"
                     || l.ApprovalStatus == "Pending")

                    && l.StartDate.Date >= leaveFromDate.Date
                    && l.StartDate.Date <= leaveToDate.Date

                group l by new
                {
                    lt.DetailName,
                    l.ApprovalStatus
                } into g

                select new LeaveSummaryVM
                {
                    LeaveTypeName =
                        g.Key.DetailName
                        + " ("
                        + g.Key.ApprovalStatus
                        + ")",

                    Count = g.Count()
                }

            ).ToListAsync();

            // =====================================================
            // VIEW BAGS FOR ANNOUNCEMENT MODAL
            // =====================================================

            ViewBag.Departments = await _db.DepartmentMasters
                .Select(d => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = d.DepartmentId.ToString(),
                    Text = d.DepartmentName
                }).ToListAsync();

            ViewBag.Employees = await _db.Employees
                .Where(e => e.Status == "Active")
                .Select(e => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = e.FirstName + " " + e.LastName
                }).ToListAsync();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> CreateAnnouncement(string type, string title, string message, string departmentId, string employeeId, bool isEvent, DateTime? eventDate, bool createAlarm)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return Json(new { success = false, message = "Not logged in" });

            string targetEmployeeId = "All";
            
            if (type == "Notification")
            {
                if (!string.IsNullOrEmpty(employeeId))
                {
                    targetEmployeeId = employeeId;
                }
                else if (!string.IsNullOrEmpty(departmentId))
                {
                    targetEmployeeId = "Dept_" + departmentId;
                }
            }

            string finalMessage = message;
            if (isEvent && eventDate.HasValue)
            {
                finalMessage += $"\n\nEvent Date: {eventDate.Value.ToString("dd MMM yyyy hh:mm tt")}";
                if (createAlarm)
                {
                    finalMessage += "\n[ALARM SET]";
                }
            }

            var notification = new Notification
            {
                Title = title,
                Message = finalMessage,
                ActionType = type,
                EmployeeId = targetEmployeeId,
                EmployeeName = "System",
                CreatedOn = DateTime.Now,
                IsRead = false,
                ChangedByUserId = user.Id.ToString(),
                ChangedByUserName = user.Username
            };

            _db.Notifications.Add(notification);
            await _db.SaveChangesAsync();

            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> LateArrivalsByDate(string date)
        {
            if (!DateTime.TryParse(date, out DateTime selectedDate))
                selectedDate = DateTime.Today;

            var userId = HttpContext.Session.GetInt32("UserID");
            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return Json(new List<object>());

            // Get employee IDs scoped to user's company/location
            var empQuery = _db.Employees
                .Include(e => e.EmploymentDetails)
                .Where(e => e.Status == "Active");

            if (user.RoleName != "Super Admin" && user.RoleName != "SUPERADMIN")
                empQuery = empQuery.Where(e =>
                    e.EmploymentDetails.CompanyId == user.CompanyId &&
                    e.EmploymentDetails.LocationId == user.Locationid);

            var employeeIds = await empQuery.Select(e => e.Id).ToListAsync();

            var lateRecords = await (
                from a in _db.Attendance
                join e in _db.Employees on a.EmployeeId equals e.Id
                where employeeIds.Contains(a.EmployeeId)
                      && a.ADate.Date == selectedDate.Date
                      && a.Status == "L"
                select new
                {
                    empName = e.FirstName + " " + e.LastName,
                    punchIn = a.InTime != null ? a.InTime.Value.ToString("hh:mm tt") : "--:--",
                    inMinutes = a.InTime != null ? a.InTime.Value.Hour * 60 + a.InTime.Value.Minute : 0
                }
            ).ToListAsync();

            var result = lateRecords.Select(r => new {
                r.empName,
                r.punchIn,
                lateMinutes = r.inMinutes > 0 ? Math.Max(r.inMinutes - 9 * 60, 0) : 0 // assume 9:00 AM shift start
            });

            return Json(result);
        }
    }
}


//using HRMS2.Data;
//using HRMS2.Models;
//using HRMS2.ViewModels;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//namespace HRMS2.Controllers
//{
//    [Authorize]
//    public class HRDashboardController : Controller
//    {
//        private readonly HRMSDbContext _db;

//        public HRDashboardController(HRMSDbContext db)
//        {
//            _db = db;
//        }

//        public async Task<IActionResult> Dashboard(
//            string filter = "Weekly",
//            DateTime? selectedDate = null)
//        {
//            var userId = HttpContext.Session.GetInt32("UserID");

//            if (userId == null)
//                return RedirectToAction("Login", "Login");

//            var user = await _db.Users
//                .FirstOrDefaultAsync(x => x.Id == userId);

//            if (user == null)
//                return RedirectToAction("Login", "Login");

//            var model = new HRDashboardVM();

//            // =====================================================
//            // ROLE BASED EMPLOYEE FILTER
//            // =====================================================

//            IQueryable<Employee> employeesQuery = _db.Employees
//                .Include(e => e.EmploymentDetails)
//                .Where(e => e.Status == "Active");

//            if (user.RoleName == "HR")
//            {
//                employeesQuery = employeesQuery
//                    .Where(e =>
//                        e.EmploymentDetails != null &&
//                        e.EmploymentDetails.CompanyId == user.CompanyId);

//                if (user.Locationid.HasValue)
//                {
//                    employeesQuery = employeesQuery
//                        .Where(e =>
//                            e.EmploymentDetails != null &&
//                            e.EmploymentDetails.LocationId == user.Locationid);
//                }
//            }

//            var employees = await employeesQuery.ToListAsync();

//            var employeeIds = employees.Select(e => e.Id).ToList();

//            model.TotalEmployees = employees.Count;

//            // =====================================================
//            // EMPLOYMENT TYPE SUMMARY
//            // =====================================================

//            model.PermanentEmployees = employees.Count(e =>
//                e.EmploymentDetails != null &&
//                e.EmploymentDetails.EmploymentType != null &&
//                e.EmploymentDetails.EmploymentType.ToLower() == "permanent");

//            model.ContractEmployees = employees.Count(e =>
//                e.EmploymentDetails != null &&
//                e.EmploymentDetails.EmploymentType != null &&
//                e.EmploymentDetails.EmploymentType.ToLower() == "contract");

//            // =====================================================
//            // DATE FILTER LOGIC
//            // =====================================================

//            var today = selectedDate ?? DateTime.Today;

//            DateTime fromDate = today;
//            DateTime toDate = today;

//            switch (filter)
//            {
//                case "Weekly":
//                    fromDate = today.AddDays(-6);
//                    toDate = today;
//                    break;

//                case "Monthly":
//                    fromDate = new DateTime(today.Year, today.Month, 1);
//                    toDate = fromDate.AddMonths(1).AddDays(-1);
//                    break;

//                default:
//                    fromDate = today;
//                    toDate = today;
//                    break;
//            }

//            // =====================================================
//            // TODAY ATTENDANCE SUMMARY
//            // =====================================================

//            model.TodayPresent = await _db.Attendance
//                .Where(a =>
//                    employeeIds.Contains(a.EmployeeId) &&
//                    a.ADate.Date >= fromDate.Date &&
//                    a.ADate.Date <= toDate.Date &&
//                    a.Status == "P")
//                .CountAsync();

//            model.TodayAbsent = await _db.Attendance
//                .Where(a =>
//                    employeeIds.Contains(a.EmployeeId) &&
//                    a.ADate.Date >= fromDate.Date &&
//                    a.ADate.Date <= toDate.Date &&
//                    a.Status == "A")
//                .CountAsync();

//            model.WeekOff = await _db.Attendance
//                .Where(a =>
//                    employeeIds.Contains(a.EmployeeId) &&
//                    a.ADate.Date >= fromDate.Date &&
//                    a.ADate.Date <= toDate.Date &&
//                    a.Status == "WO")
//                .CountAsync();

//            model.Holiday = await _db.Attendance
//                .Where(a =>
//                    employeeIds.Contains(a.EmployeeId) &&
//                    a.ADate.Date >= fromDate.Date &&
//                    a.ADate.Date <= toDate.Date &&
//                    a.Status == "H")
//                .CountAsync();

//            // =====================================================
//            // ATTENDANCE LIST
//            // =====================================================

//            model.TodayAttendanceList = await (
//                from a in _db.Attendance
//                join e in _db.Employees
//                    on a.EmployeeId equals e.Id
//                where employeeIds.Contains(a.EmployeeId)
//                      && a.ADate.Date >= fromDate.Date
//                      && a.ADate.Date <= toDate.Date
//                select new TodayAttendanceVM
//                {
//                    EmpCode = e.EmployeeCode,
//                    EmpName = e.FirstName + " " + e.LastName,
//                    Status = a.Status
//                }).ToListAsync();

//            // =====================================================
//            // GRAPH DATA
//            // =====================================================

//            model.WeeklyAttendance = new List<AttendanceFilterVM>();

//            var last7Days = Enumerable.Range(0, 7)
//                .Select(i => today.AddDays(-6 + i))
//                .ToList();

//            foreach (var date in last7Days)
//            {
//                var data = await _db.Attendance
//                    .Where(a =>
//                        employeeIds.Contains(a.EmployeeId) &&
//                        a.ADate.Date == date.Date)
//                    .GroupBy(a => a.Status)
//                    .Select(g => new
//                    {
//                        Status = g.Key,
//                        Count = g.Count()
//                    })
//                    .ToListAsync();

//                model.WeeklyAttendance.Add(new AttendanceFilterVM
//                {
//                    DayName = date.ToString("ddd"),

//                    Present = data
//                        .FirstOrDefault(x => x.Status == "P")?.Count ?? 0,

//                    Absent = data
//                        .FirstOrDefault(x => x.Status == "A")?.Count ?? 0,

//                    WeekOff = data
//                        .FirstOrDefault(x => x.Status == "WO")?.Count ?? 0,

//                    Holiday = data
//                        .FirstOrDefault(x => x.Status == "H")?.Count ?? 0
//                });
//            }

//            model.TotalP = model.WeeklyAttendance.Sum(x => x.Present);
//            model.TotalA = model.WeeklyAttendance.Sum(x => x.Absent);
//            model.TotalWO = model.WeeklyAttendance.Sum(x => x.WeekOff);
//            model.TotalH = model.WeeklyAttendance.Sum(x => x.Holiday);

//            // =====================================================
//            // PAYROLL
//            // =====================================================

//            model.TotalPayroll = await _db.PayrollSalaryDetails
//                .Where(p => employeeIds.Contains(p.EmployeeId))
//                .SumAsync(p => (decimal?)p.Amount) ?? 0;

//            // =====================================================
//            // NEW JOINERS
//            // =====================================================

//            var last30Days = DateOnly.FromDateTime(today.AddDays(-30));

//            model.NewJoinees = employees.Count(e =>
//                e.EmploymentDetails != null &&
//                e.EmploymentDetails.DateOfJoining.HasValue &&
//                e.EmploymentDetails.DateOfJoining.Value >= last30Days);

//            // =====================================================
//            // PENDING APPROVALS
//            // =====================================================

//            var currentDate = DateTime.Today;

//            model.PendingApprovals = await (
//                from l in _db.LeaveApply
//                join lt in _db.LookupDetails
//                    on l.LeaveTypeID equals lt.Id
//                where l.ApprovalStatus == "Pending"
//                      && l.EndDate.Date >= currentDate.Date
//                orderby l.StartDate ascending
//                select new LeaveApply
//                {
//                    id = l.id,
//                    EmployeeID = l.EmployeeID,
//                    EmployeeName = l.EmployeeName,
//                    DepartmentID = l.DepartmentID,
//                    LeaveTypeID = l.LeaveTypeID,
//                    StartDate = l.StartDate,
//                    EndDate = l.EndDate,
//                    Duration = l.Duration,
//                    Reason = l.Reason,
//                    ApprovalStatus = l.ApprovalStatus,
//                    ApproverRemarks = lt.DetailName
//                })
//                .Take(10)
//                .ToListAsync();
//            // =====================================================
//            // ACTIVE / INACTIVE EMPLOYEES
//            // =====================================================

//            model.ActiveEmployees = await _db.Employees
//                .CountAsync(x => x.Status == "Active");

//            model.InActiveEmployees = await _db.Employees
//                .CountAsync(x => x.Status == "Inactive");

//            // =====================================================
//            // APPLICATIONS
//            // Total ResumeBank Count
//            // =====================================================

//            model.TotalApplications = await _db.ResumeBanks
//                .CountAsync();

//            model.TotalApplicants = model.TotalApplications;

//            // =====================================================
//            // SCREENING
//            // Interview Evaluation Status = Hold
//            // =====================================================

//            model.TotalScreening = await _db.InterviewEvaluations
//                .CountAsync(x => x.Recommended == "Hold");

//            // =====================================================
//            // INTERVIEW
//            // Interview Evaluation Status = Selected OR Hold
//            // =====================================================

//            model.TotalInterview = await _db.InterviewEvaluations
//                .CountAsync(x =>
//                    x.Recommended == "Selected"
//                    || x.Recommended == "Hold");

//            // =====================================================
//            // HIRED
//            // Interview Evaluation Status = Selected
//            // =====================================================

//            model.TotalHiredRecruitment = await _db.InterviewEvaluations
//                .CountAsync(x => x.Recommended == "Selected");

//            model.TotalHired = model.TotalHiredRecruitment;

//            model.TotalVacancies = await _db.JobVacancyRequests
//    .SumAsync(x => (int?)x.NoOfVacancies) ?? 0;
//            // =====================================================
//            // RECRUITMENT PLAN
//            // =====================================================

//            model.TotalRecruitmentPlans = await _db.RecruitmentPlans
//                .CountAsync();

//            // =====================================================
//            // RECRUITMENT PERCENTAGES
//            // =====================================================

//            var totalStages =
//                model.TotalApplications +
//                model.TotalScreening +
//                model.TotalInterview +
//                model.TotalHiredRecruitment;

//            if (totalStages > 0)
//            {
//                model.ApplicationsPercent = Math.Round(
//                    ((decimal)model.TotalApplications / totalStages) * 100, 2);

//                model.ScreeningPercent = Math.Round(
//                    ((decimal)model.TotalScreening / totalStages) * 100, 2);

//                model.InterviewPercent = Math.Round(
//                    ((decimal)model.TotalInterview / totalStages) * 100, 2);

//                model.HiredPercent = Math.Round(
//                    ((decimal)model.TotalHiredRecruitment / totalStages) * 100, 2);
//            }
//            else
//            {
//                model.ApplicationsPercent = 0;
//                model.ScreeningPercent = 0;
//                model.InterviewPercent = 0;
//                model.HiredPercent = 0;
//            }


//            // =====================================================
//            // LEAVE TYPE DISTRIBUTION
//            // =====================================================

//            model.LeaveTypeSummary = await (

//                from l in _db.LeaveApply

//                join lt in _db.LookupDetails
//                    on l.LeaveTypeID equals lt.Id

//                where
//                    (l.ApprovalStatus == "Approved"
//                     || l.ApprovalStatus == "Pending")

//                    && l.StartDate.Date >= fromDate.Date
//                    && l.StartDate.Date <= toDate.Date

//                group l by new
//                {
//                    lt.DetailName,
//                    l.ApprovalStatus
//                } into g

//                select new LeaveSummaryVM
//                {
//                    LeaveTypeName = g.Key.DetailName + " (" + g.Key.ApprovalStatus + ")",
//                    Count = g.Count()
//                }

//            ).ToListAsync();

//            return View(model);
//        }
//    }
//}





























