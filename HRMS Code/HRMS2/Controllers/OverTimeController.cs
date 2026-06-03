using System.Security.Claims;
using System.Text.Json;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Models.DTO;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;


namespace HRMS2.Controllers
{
    [Authorize]
    public class OverTimeController : Controller
    {
       // private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _db;
        private readonly IDropdownService _dropdownService;
        private readonly PermissionHelper _permissionHelper;
        public OverTimeController(PermissionHelper permissionHelper, HRMSDbContext db, IDropdownService dropdownService)
        {
            _permissionHelper = permissionHelper;
            _db = db;
            _dropdownService = dropdownService;
        }
        #region Index
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            //var pageId = await _db.Pages.Where(p => p.PageName == "OverTime").Select(p => p.PageID).FirstOrDefaultAsync();

            //if (pageId == Guid.Empty)
            //    return NotFound("Page not found in database.");

            //var permissionTasks = new[]
            //{
            //    _permissionHelper.HasPermissionAsync(pageId, 1),
            //    _permissionHelper.HasPermissionAsync(pageId, 3),
            //    _permissionHelper.HasPermissionAsync(pageId, 4),
            //    _permissionHelper.HasPermissionAsync(pageId, 5),
            //    _permissionHelper.HasPermissionAsync(pageId, 6)
            //};

            //await Task.WhenAll(permissionTasks);

            //bool canAdd = permissionTasks[0].Result;
            //bool canEdit = permissionTasks[1].Result;
            //bool canView = permissionTasks[2].Result;
            //bool canNoAccess = permissionTasks[3].Result;
            //bool canFullAccess = permissionTasks[4].Result;


            //if (canNoAccess || !canView)
            //    return RedirectToAction("AccessDenied", "Login");

            //if (canFullAccess)
            //    canAdd = canEdit = canView = true;

            //ViewBag.CanAdd = canAdd;
            //ViewBag.CanEdit = canEdit;
            var pageId = await _db.Pages
   .Where(p => p.PageName == "OverTime")
   .Select(p => p.PageID)
   .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found.");

            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

            if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = true;
            }

            if (!canView)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            User? user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.UserID == userId);

            if (user == null)
            {
                return RedirectToAction("AccessDenied", "Login");
            }
            int userRoleId = user.RoleId;
            // ✅ Base query (single place)
            IQueryable<OverTime> query = _db.OverTime
                .AsNoTracking()
                .Include(x => x.Employee).ThenInclude(x => x.EmploymentDetails)
                .Include(x => x.Department)
                .Include(x => x.Shift);

            if (User.IsInRole("Admin") || User.IsInRole("Super Admin"))
            {
                // no filter
            }
            else if (User.IsInRole("HR"))
            {
                bool isGlobal = await _db.LocationMasters
                    .Where(x => x.LocationId == user.Locationid && x.IsActive)
                    .Select(x => x.IsGlobal)
                    .FirstOrDefaultAsync();

                query = isGlobal
                    ? query.Where(ot => ot.Employee.EmploymentDetails.CompanyId == user.CompanyId)
                    : query.Where(ot => ot.Employee.EmploymentDetails.LocationId == user.Locationid);
            }
            else if (User.IsInRole("Supervisor"))
            {
                query = query.Where(x =>
                    x.EmployeeId == userId ||
                    x.Employee.EmploymentDetails.ReportingManagerId == userId);
            }
            else
            {
                query = query.Where(x => x.EmployeeId == userId);
            }

            var overtimes = await query.OrderByDescending(x => x.CreatedOn).ToListAsync();

            var empIds = overtimes.Select(x => x.EmployeeId).Distinct().ToList();
            var dates = overtimes.Select(x => x.OverTimeDate).Distinct().ToList();

            var attendanceDict = await _db.Attendance
                .Where(a => empIds.Contains(a.EmployeeId) &&
                            dates.Contains(DateOnly.FromDateTime(a.ADate)))
                .GroupBy(a => new { a.EmployeeId, Date = DateOnly.FromDateTime(a.ADate) })
                .ToDictionaryAsync(
                    g => (g.Key.EmployeeId, g.Key.Date),
                    g => g.Select(x => x.OvertimeHours).FirstOrDefault()
                );

            #region APPROVAL MATRIX

            var configList = await _db.ApprovalConfigurations.AsNoTracking()
                .Where(c => c.IsActive && c.ApprovalTypeId == 110)
                .ToListAsync();

            var configDict = configList.ToDictionary(
                x => (x.CompanyId, x.LocationId),
                x => x
            );

            foreach (var ot in overtimes)
            {
                attendanceDict.TryGetValue(
                    (ot.EmployeeId, ot.OverTimeDate),
                    out var attendance);

                ot.ActualOverTimeHours = attendance;
                ot.CanApprove = false;

                if (ot.EmployeeId == userId)
                    continue;

                if (!configDict.TryGetValue(
                    (ot.Employee.EmploymentDetails.CompanyId,
                     ot.Employee.EmploymentDetails.LocationId),
                    out var config))
                    continue;

                var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);
                var myRole = approvers?.FirstOrDefault(a => a.RoleID == userRoleId);

                if (myRole == null)
                    continue;

                if (ot.Status == "Pending" ||
                   (ot.Status != "Pending" &&
                    ot.ApproverLevel > myRole.Level &&
                    config.ApproverT1OverrideRoleId == myRole.RoleID))
                {
                    ot.CanApprove = true;
                    ot.ApproverId = userId;
                    ot.ApproverLevel = myRole.Level;
                }
            }
            #endregion

            await LoadDropDowns();

            ViewBag.Overtime = overtimes;
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
           
            return View();
        }
        #endregion

        #region Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(OverTime overTime) // Used for OT revise
        {
            if (!ModelState.IsValid)
            {
                await LoadDropDowns();
                return View(overTime);
            }
            overTime.Status = "Pending";
            overTime.ApproverId = null;
            overTime.ApproverLevel = null;
            overTime.Remarks = null;
            overTime.ApprovedOn = null;
            overTime.CreatedBy = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            overTime.CreatedOn = DateTime.Now;

            if (overTime.Id == 0)
            {
                await _db.OverTime.AddAsync(overTime);
                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = "✅ Over Time created successfully, awaiting approval!!";
                await LoadDropDowns();
                return View(new OverTime
                {
                    DepartmentId = overTime.DepartmentId,
                    ShiftId = overTime.ShiftId,
                    OverTimeDate = overTime.OverTimeDate,
                });
            }
            else
            {
                _db.OverTime.Update(overTime);
                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = "✅ Over Time revised successfully, awaiting approval!!";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> MultiOT()
        {
            await LoadDropDowns();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> MultiOT([FromBody] BulkOvertimeRequest model)
        {
            try
            {
                if (model == null || model.Employees == null || !model.Employees.Any())
                    return BadRequest("No employees selected");
                List<OverTime> ots = new();
                foreach (var emp in model.Employees)
                {
                    // save overtime request
                    var ot = new OverTime
                    {
                        EmployeeId = emp.EmployeeId,
                        OverTimeHours = new TimeOnly(emp.OverTimeHours, 0),
                        OverTimeDate = model.OverTimeDate,
                        Purpose = model.Purpose,
                        DepartmentId = model.DepartmentId,
                        ShiftId = model.ShiftId,
                        Status = "Pending",
                        ApproverId = null,
                        ApproverLevel = null,
                        Remarks = null,
                        ApprovedOn = null,
                        CreatedBy = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)),
                        CreatedOn = DateTime.Now
                    };
                    ots.Add(ot);
                }
                await _db.OverTime.AddRangeAsync(ots);

                await _db.SaveChangesAsync();
                TempData["SuccessMessage"] = "✅ Over Time applied successfully, awaiting approval!!";
                return Ok();
            }
            catch (Exception e)
            {
                return BadRequest(new { InnerException = e.InnerException.Message, Message = e.Message });
            }
        }
        #endregion

        #region Approval Request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveOT(ApproveDTO model)
        {
            var overtime = await _db.OverTime.FirstOrDefaultAsync(x => x.Id == model.Id);

            if (overtime == null)
                return NotFound();

            var currentUserId = int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier));

            overtime.Status = model.Status;
            overtime.ApproverId = model.ApproverId;
            overtime.ApproverLevel = model.ApproverLevel;
            overtime.Remarks = model.Remarks;
            overtime.ApprovedOn = DateTime.UtcNow;

            Attendance? attendance = await _db.Attendance.Where(a => a.EmployeeId == overtime.EmployeeId && DateOnly.FromDateTime(a.ADate) == overtime.OverTimeDate).FirstOrDefaultAsync();
            List<PolicyMaster>? policies = await _db.PolicyMasters.Where(p => p.IsActive && p.PolicyType.Trim() == "OT").Include(x => x.PolicyConditions).ToListAsync();
            decimal otHours = (decimal)(overtime.OverTimeHours.Value.Hour + (overtime.OverTimeHours.Value.Minute / 60.0));
            decimal? policyValue = policies
                .SelectMany(p => p.PolicyConditions)
                .Where(c => otHours >= c.MinRange
                         && (c.MaxRange == null || otHours <= c.MaxRange)
                         && c.Value.HasValue)
                .OrderByDescending(c => c.MinRange)
                .Select(c => (decimal?)c.Value.Value)
                .FirstOrDefault();
            decimal finalOt;
            if (policyValue.HasValue && policyValue > 0)
            {
                finalOt = policyValue.Value;
            }
            else
            {
                int hoursPart = (int)otHours;
                int minutesPart = (int)((otHours - hoursPart) * 60);

                if (minutesPart <= 15)
                    minutesPart = 0;
                else if (minutesPart <= 45)
                    minutesPart = 30;
                else
                {
                    hoursPart += 1;
                    minutesPart = 0;
                }

                finalOt = hoursPart + (minutesPart / 60m);
            }

            int hours = (int)finalOt;
            int minutes = (int)((finalOt - hours) * 60);

            if (attendance == null)
            {
                attendance.ApprovedOvertimeHours = new TimeOnly(hours, minutes);
                _db.Attendance.Update(attendance);
            }
            else
            {
                attendance = new Attendance
                {
                    ADate = overtime.OverTimeDate.ToDateTime(TimeOnly.MinValue),
                    EmployeeId = overtime.EmployeeId,
                    Status = "P",
                    ApprovedOvertimeHours = new TimeOnly(hours, minutes),
                };
                await _db.Attendance.AddAsync(attendance);
            }
            await _db.SaveChangesAsync();

            TempData["Success"] = "Overtime request updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> MultiApproveOT(string selectedItemsJson, string status, string remarks)
        {
            var items = Newtonsoft.Json.JsonConvert.DeserializeObject<List<MultiApproveDto>>(selectedItemsJson);
            OverTime ot;
            Attendance? att;
            List<PolicyMaster>? policies = await _db.PolicyMasters.Where(p => p.IsActive && p.PolicyType.Trim() == "OT").Include(x => x.PolicyConditions).ToListAsync();

            foreach (MultiApproveDto item in items)
            {
                ot = await _db.OverTime.FirstOrDefaultAsync(x => x.Id == item.Id);
                if (ot == null)
                    continue;
                att = await _db.Attendance.Where(a => a.EmployeeId == ot.EmployeeId && DateOnly.FromDateTime(a.ADate) == ot.OverTimeDate).FirstOrDefaultAsync();
                decimal otHours = (decimal)(ot.OverTimeHours.Value.Hour + (ot.OverTimeHours.Value.Minute / 60.0));
                decimal? policyValue = policies
                    .SelectMany(p => p.PolicyConditions)
                    .Where(c => otHours >= c.MinRange
                             && (c.MaxRange == null || otHours <= c.MaxRange)
                             && c.Value.HasValue)
                    .OrderByDescending(c => c.MinRange)
                    .Select(c => (decimal?)c.Value.Value)
                    .FirstOrDefault();
                decimal finalOt;
                if (policyValue.HasValue && policyValue > 0)
                {
                    finalOt = policyValue.Value;
                }
                else
                {
                    int hoursPart = (int)otHours;
                    int minutesPart = (int)((otHours - hoursPart) * 60);

                    if (minutesPart <= 15)
                        minutesPart = 0;
                    else if (minutesPart <= 45)
                        minutesPart = 30;
                    else
                    {
                        hoursPart += 1;
                        minutesPart = 0;
                    }

                    finalOt = hoursPart + (minutesPart / 60m);
                }

                int hours = (int)finalOt;
                int minutes = (int)((finalOt - hours) * 60);
                if (att != null)
                {
                    att.ApprovedOvertimeHours = new TimeOnly(hours, minutes);
                    _db.Attendance.Update(att);
                }
                else
                {
                    att = new Attendance
                    {
                        ADate = ot.OverTimeDate.ToDateTime(TimeOnly.MinValue),
                        EmployeeId = ot.EmployeeId,
                        Status = "P",
                        ApprovedOvertimeHours = new TimeOnly(hours, minutes),
                    };
                    await _db.Attendance.AddAsync(att);
                }

                ot.ApproverId = item.ApproverId;
                ot.ApproverLevel = item.ApproverLevel;
                ot.Status = status;
                ot.Remarks = remarks;
            }
            await _db.SaveChangesAsync();
            if (status == "Approved")
                TempData["Success"] = "Overtime Requests approved successfully";
            else if (status == "Rejected")
                TempData["Success"] = "Overtime Requests rejected successfully";

            return RedirectToAction("Index");
        }
        #endregion

        #region Helper Methods
        private async Task LoadDropDowns()
        {
            int empId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            User? user = await _db.Users.FirstOrDefaultAsync(x => x.UserID == empId);
            if (User.IsInRole("Admin"))
            {
                ViewBag.Department = await _dropdownService.GetDepartmentSelectList(null);
            }
            else if (User.IsInRole("HR"))
            {
                var isGlobalLoc = _db.LocationMasters.FirstOrDefault(x => x.LocationId == user.Locationid).IsGlobal;
                if (isGlobalLoc)
                {
                    ViewBag.Department = await _dropdownService.GetDepartmentSelectList(null);
                }
                else
                {
                    ViewBag.Department = await _dropdownService.GetDepartmentSelectList(user.Locationid);
                }
            }
            else if (User.IsInRole("Supervisor"))
            {
                ViewBag.Department = await _dropdownService.GetDepartmentSelectList(user.Locationid);
            }
            else
            {
                ViewBag.Department = await _db.DepartmentMasters.Where(x => x.DepartmentId == user.Department).Select(x => new SelectListItem
                {
                    Value = x.DepartmentId.ToString(),
                    Text = x.DepartmentName
                }).ToListAsync();
            }
            ViewBag.Shift = await _dropdownService.GetShiftSelectList(user.Locationid);
        }

        private async Task<AttendaceOvertimeReport>? GetAttendanceForReport(DateOnly attDate, string empCode, int employeeId, TimeOnly shiftStart, TimeOnly shiftEnd)
        {
            Attendance? attendance = await _db.Attendance.Where(a => a.Employee.EmployeeCode == empCode && DateOnly.FromDateTime(a.ADate) == attDate).FirstOrDefaultAsync();
            if (attendance != null && attendance.OutTime != null && attendance.InTime != null)
            {
                TimeSpan shiftDuration;

                if (shiftEnd >= shiftStart)
                {
                    shiftDuration = shiftEnd.ToTimeSpan() - shiftStart.ToTimeSpan();
                }
                else
                {
                    shiftDuration = (TimeSpan.FromHours(24) - shiftStart.ToTimeSpan()) + shiftEnd.ToTimeSpan();
                }
                AttendaceOvertimeReport result = new AttendaceOvertimeReport
                {
                    workedDuration = attendance.TotalWorkingHours ?? new TimeOnly(),
                    shiftDuration = TimeOnly.FromTimeSpan(shiftDuration),
                    overtimeHours = attendance.OvertimeHours ?? new TimeOnly()
                };
                return result;
            }
            return new();
        }
        #endregion

        #region API Calls
        public async Task<IActionResult> GetPostEmployeesApi(int? departmentId, int? shiftId, DateOnly overTimeDate)
        {
            try
            {
                var department = await _db.DepartmentMasters
                    .Where(d => d.DepartmentId == departmentId)
                    .Select(d => new { d.Ref_CompanyId, d.Ref_LocationId })
                    .FirstOrDefaultAsync();

                if (department == null)
                    return BadRequest("Invalid department");

                var weekOff = await _db.WeekOff
                    .Where(x => x.CompanyId == department.Ref_CompanyId &&
                                x.LocationId == department.Ref_LocationId &&
                                DateOnly.FromDateTime(x.Fromdate) <= overTimeDate &&
                                DateOnly.FromDateTime(x.Todate) >= overTimeDate)
                    .Select(x => new { x.WeekOffDay1, x.WeekOffDay2 })
                    .FirstOrDefaultAsync();

                var holidayExists = await _db.HolidayMasters.AnyAsync(h =>
                    h.Ref_CompanyId == department.Ref_CompanyId &&
                    h.Ref_LocationId == department.Ref_LocationId &&
                    h.IsActive &&
                    DateOnly.FromDateTime(h.HolidayFromDate) <= overTimeDate &&
                    DateOnly.FromDateTime(h.HolidayToDate) >= overTimeDate
                );

                var isWeekOff = weekOff != null &&
                    (overTimeDate.DayOfWeek.ToString().ToLower() == weekOff.WeekOffDay1.ToLower() ||
                     overTimeDate.DayOfWeek.ToString().ToLower() == weekOff.WeekOffDay2.ToLower());

                // Base query
                var employeeQuery = _db.Employees
                    .Where(x => x.EmploymentDetails != null &&
                                x.EmploymentDetails.IsEligibleForOvertime &&
                                x.EmploymentDetails.DepartmentId == departmentId);

                // Apply shift filter only if NOT weekoff/holiday
                if (!(isWeekOff || holidayExists))
                {
                    employeeQuery = employeeQuery.Where(e =>
                        _db.EmployeeShifts.Any(s =>
                            s.EmployeeId == e.Id &&
                            s.ShiftId == shiftId &&
                            DateOnly.FromDateTime(s.ShiftDate) == overTimeDate));
                }

                // Final query with joins (NO loops)
                var data = await (
                    from emp in employeeQuery

                    join att in _db.Attendance
                        .Where(a => DateOnly.FromDateTime(a.ADate) == overTimeDate)
                        on emp.Id equals att.EmployeeId into attGroup
                    from attendance in attGroup.DefaultIfEmpty()

                    where !_db.OverTime.Any(o =>
                        o.EmployeeId == emp.Id &&
                        o.DepartmentId == departmentId &&
                        o.ShiftId == shiftId &&
                        o.OverTimeDate == overTimeDate)

                    select new OvertimeEmployeeDTO
                    {
                        EmployeeId = emp.Id,
                        EmployeeCode = emp.EmployeeCode,
                        EmployeeName = emp.FirstName + " " + emp.LastName,
                        ActualWorkedHours = attendance != null ? attendance.OvertimeHours : null,
                        OverTimeId = 0,
                        Purpose = null
                    }
                ).ToListAsync();

                return Json(data);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message,
                    details = ex.InnerException?.Message
                });
            }
        }
        #endregion

        #region Report
        public byte[] GenerateOTReportExcel(List<OvertimeReportVM> data)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var package = new ExcelPackage();

            var sheet = package.Workbook.Worksheets.Add("OT Report");

            // Load data
            sheet.Cells["A1"].LoadFromCollection(data, true);

            int totalCols = typeof(OvertimeReportVM).GetProperties().Length;

            // ✅ 1. Bold Header + Background Color
            using (var range = sheet.Cells[1, 1, 1, totalCols])
            {
                range.Style.Font.Bold = true;
                range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
            }

            // ✅ 2. AutoFit + Freeze Header
            sheet.Cells.AutoFitColumns();
            sheet.View.FreezePanes(2, 1);

            // ✅ 3. Date Column Formatting (Column 7 = Date)
            sheet.Column(7).Style.Numberformat.Format = "dd-mm-yyyy";

            return package.GetAsByteArray();
        }
        private async Task<List<OvertimeReportVM>> GetOTReportData()
        {
            var data = await _db.OverTime
                .Select(x => new
                {
                    x.Employee.EmployeeCode,
                    EmployeeName = x.Employee.GetFullName(),
                    Company = x.Employee.EmploymentDetails.Company.CompanyName,
                    Location = x.Employee.EmploymentDetails.Location.LocationName,
                    Department = x.Employee.EmploymentDetails.Department.DepartmentName,
                    Designation = x.Employee.EmploymentDetails.Designation.DesignationName,
                    Date = x.OverTimeDate,
                    ShiftStart = x.Shift.StartTime,
                    ShiftEnd = x.Shift.EndTime,
                    x.OverTimeHours,
                    Status = x.Status,
                    Remarks = x.Remarks,
                    x.EmployeeId
                })
                .ToListAsync();

            var result = new List<OvertimeReportVM>();

            foreach (var x in data)
            {
                var temp = await GetAttendanceForReport(
                    x.Date,
                    x.EmployeeCode,
                    x.EmployeeId,
                    TimeOnly.FromTimeSpan(x.ShiftStart),
                    TimeOnly.FromTimeSpan(x.ShiftEnd)
                );

                result.Add(new OvertimeReportVM
                {
                    EmployeeCode = x.EmployeeCode,
                    EmployeeName = x.EmployeeName,
                    Company = x.Company,
                    Location = x.Location,
                    Department = x.Department,
                    Designation = x.Designation,
                    Date = x.Date.ToString("dd-MM-yyyy"),
                    Shift = x.ShiftStart.ToString(@"hh\:mm") + "-" + x.ShiftEnd.ToString(@"hh\:mm"),
                    ShiftHours = temp != null ? temp.shiftDuration.ToString(@"HH:mm") : "",
                    WorkingHours = temp != null ? temp.workedDuration.ToString(@"HH:mm") : "",
                    OvertimeHours = temp != null ? temp.overtimeHours.ToString(@"HH:mm") : "",
                    AppliedOvertimeHours = x.OverTimeHours?.ToString("HH:mm") ?? "",
                    OTRate = 0,
                    OTAmount = 0,
                    Status = x.Status,
                    Remarks = x.Remarks
                });
            }

            return result;
        }
        public async Task<IActionResult> ExportOTReport()
        {
            var data = await GetOTReportData();

            var bytes = GenerateOTReportExcel(data);

            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"OT_Report_{DateTime.Now:ddMMyyyy}.xlsx"
            );
        }
        public async Task<IActionResult> Report()
        {
            var data = await GetOTReportData();
            return View(data);
        }
        #endregion
    }
    public class AttendaceOvertimeReport
    {
        public TimeOnly workedDuration;
        public TimeOnly shiftDuration;
        public TimeOnly overtimeHours;
    }
}

