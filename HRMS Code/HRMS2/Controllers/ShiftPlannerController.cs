using ClosedXML.Excel;
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
public class ShiftPlannerController : Controller
{
    private readonly HRMSDbContext _context;
    private readonly UserAccessHelper _userAccess;
    private readonly UserAccessHelpers _usersAccess;

    public ShiftPlannerController(HRMSDbContext context, UserAccessHelper userAccess, UserAccessHelpers usersAccess)
    {
        _context = context;
        _userAccess = userAccess;
        _usersAccess = usersAccess;


    }


    [HttpGet]
    public IActionResult GetLocations(int companyId)
    {
        return Json(
            _context.LocationMasters
                .Where(l => l.Ref_CompanyId == companyId && l.IsActive)
                .Select(l => new
                {
                    value = l.LocationId,
                    text = l.LocationName
                }).ToList()
        );
    }

    [HttpGet]
    public IActionResult GetDepartments(int companyId, int locationId)
    {
        var depts = _context.Employees
            .Where(e => e.EmploymentDetails.CompanyId == companyId && e.EmploymentDetails.LocationId == locationId && e.EmploymentDetails.Department.IsActive)
            .Select(e => new
            {
                value = e.EmploymentDetails.DepartmentId,
                text = e.EmploymentDetails.Department.DepartmentName
            }).ToList();

        return Json(depts.Distinct().ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Index(
    int? CompanyId, int? LocationId, string PlanType,
    int? Month, int? Year, DateTime? WeekFromDate, int? Department)
    {
        var model = new ShiftPlannerVM
        {
            CompanyId = CompanyId ?? 0,
            LocationId = LocationId ?? 0,
            PlanType = PlanType,
            Month = Month,
            Year = Year,
            WeekFromDate = WeekFromDate,
            Department = Department
        };

        await LoadDropdowns(model);

        if (model.CompanyId > 0 &&
            model.LocationId > 0 &&
            !string.IsNullOrEmpty(model.PlanType))
        {
            await GenerateGrid(model);
        }

        return View(model);
    }


    [HttpPost]
    public async Task<IActionResult> Index(ShiftPlannerVM model)
    {
        await LoadDropdowns(model);

        // ===== COMMON VALIDATION =====
        if (model.CompanyId == 0)
            ModelState.AddModelError(nameof(model.CompanyId), "Please select Company");

        if (model.LocationId == 0)
            ModelState.AddModelError(nameof(model.LocationId), "Please select Location");

        if (string.IsNullOrEmpty(model.PlanType))
            ModelState.AddModelError(nameof(model.PlanType), "Please select Plan Type");

        // ===== MONTHLY =====
        if (model.PlanType == "Monthly")
        {
            if (!model.Month.HasValue)
                ModelState.AddModelError(nameof(model.Month), "Please select Month");

            if (!model.Year.HasValue)
                ModelState.AddModelError(nameof(model.Year), "Please select Year");
        }

        // ===== WEEKLY =====
        if (model.PlanType == "Weekly")
        {
            if (!model.WeekFromDate.HasValue)
                ModelState.AddModelError(nameof(model.WeekFromDate), "Please select Week From Date");
        }

        if (!ModelState.IsValid)
            return View(model);

        // 🚨 IMPORTANT: CHECK ACTIVE EMPLOYEES
        bool hasEmployees = _context.Employees.Any(e =>
            e.Status == "Active" &&
            e.EmploymentDetails.CompanyId == model.CompanyId &&
            e.EmploymentDetails.LocationId == model.LocationId &&
            (!model.Department.HasValue || e.EmploymentDetails.DepartmentId == model.Department.Value)
        );

        if (!hasEmployees)
        {
            ModelState.AddModelError("",
                "No active employees found for the selected Company, Location and Department.");
            return View(model);
        }

        await GenerateGrid(model);
        return View(model);
    }





    private async Task GenerateGrid(ShiftPlannerVM model)
    {
        model.Dates.Clear();
        model.Rows.Clear();

        // ---------- DATE GENERATION ----------
        if (model.PlanType == "Monthly")
        {
            if (!model.Month.HasValue || !model.Year.HasValue) return;

            int days = DateTime.DaysInMonth(model.Year.Value, model.Month.Value);
            for (int d = 1; d <= days; d++)
                model.Dates.Add(new DateTime(model.Year.Value, model.Month.Value, d));
        }
        else
        {
            if (!model.WeekFromDate.HasValue) return;

            for (int i = 0; i < 7; i++)
                model.Dates.Add(model.WeekFromDate.Value.AddDays(i));
        }

        DateTime startDate = model.Dates.Min().Date;
        DateTime endDate = model.Dates.Max().Date;

        // ---------- HOLIDAYS (CORRECT) ----------
        var holidays = _context.HolidayMasters
            .Where(h =>
                h.Ref_CompanyId == model.CompanyId &&
                h.Ref_LocationId == model.LocationId &&
                h.IsActive)
            .Select(h => new
            {
                From = h.HolidayFromDate.Date,
                To = h.HolidayToDate.Date
            })
            .ToList();

        // ---------- WEEK OFF ----------
        var weekOffs = _context.WeekOff
            .Where(w =>
                w.CompanyId == model.CompanyId &&
                w.LocationId == model.LocationId &&
                w.Fromdate <= endDate &&
                w.Todate >= startDate)
            .ToList();

        // ---------- SAVED SHIFTS ----------
        var savedShifts = _context.EmployeeShifts
             .Where(s =>
                 s.CompanyId == model.CompanyId &&
                 s.LocationId == model.LocationId &&
                 s.ShiftDate >= startDate &&
                 s.ShiftDate <= endDate)
             .ToList();

        // ---------- EMPLOYEES ----------
        var employees = _context.Employees.Where(e =>
      e.EmploymentDetails.CompanyId == model.CompanyId
      && e.EmploymentDetails.LocationId == model.LocationId
      && e.Status == "Active"
      && (!model.Department.HasValue
          || e.EmploymentDetails.DepartmentId == model.Department.Value)
  )
  .Select(e => new
  {
      e.Id,
      e.EmployeeCode,
      Name = e.GetFullName(),
      Designation = e.EmploymentDetails.Designation.DesignationName
  })
  .ToList();

        foreach (var emp in employees)
        {
            var row = new EmployeeShiftRow
            {
                EmployeeId = emp.Id,
                EmployeeCode = emp.EmployeeCode,
                EmployeeName = emp.Name,
                Designation = emp.Designation
            };

            foreach (var date in model.Dates)
            {
                // NEW Holiday check
                bool isHoliday = holidays.Any(h =>
                    date.Date >= h.From.Date &&
                    date.Date <= h.To.Date);

                // NEW  WeekOff check
                bool isWeekOff = weekOffs.Any(w =>
                {
                    if (date.Date < w.Fromdate.Date || date.Date > w.Todate.Date)
                        return false;

                    string day = date.DayOfWeek.ToString();

                    return w.WeeklyOffNumber == 1
                        ? day.Equals(w.WeekOffDay1, StringComparison.OrdinalIgnoreCase)
                        : day.Equals(w.WeekOffDay1, StringComparison.OrdinalIgnoreCase)
                          || day.Equals(w.WeekOffDay2, StringComparison.OrdinalIgnoreCase);
                });

                // UPDATED  EXISTING SHIFT MATCH
                var exist = savedShifts.FirstOrDefault(s =>
                    s.EmployeeId == emp.Id &&   // FIXED
                    s.ShiftDate.Date == date.Date                         // FIXED
                );

                row.Shifts.Add(new ShiftCell
                {
                    Date = date,
                    ShiftId = (isHoliday || isWeekOff) ? null : exist?.ShiftId,
                    IsHoliday = isHoliday,
                    IsOff = !isHoliday && isWeekOff
                });
            }

            model.Rows.Add(row);
        }


    }
    [HttpPost]
    public async Task<IActionResult> SaveShifts(ShiftPlannerVM model)
    {
        var notifiedEmployees = new HashSet<int>();

        //var loggedUser = _usersAccess.GetLoggedInUser();

        //if (loggedUser == null || loggedUser.UserId == 0)
        //{
        //    TempData["Error"] = "Session expired. Please login again.";
        //    return RedirectToAction("Index");
        //}

        //string changedByUserId = loggedUser.UserId.ToString();
        //string changedByUserName = loggedUser.UserName;


        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        var userNameClaim = User.FindFirst(ClaimTypes.Name);

        string changedByUserId = "";
        string changedByUserName = "";

        if (userIdClaim != null)
        {
            changedByUserId = userIdClaim.Value;
            changedByUserName = userNameClaim?.Value ?? "";
        }
        else
        {
            changedByUserId = "SYSTEM";
            changedByUserName = "SYSTEM";
        }
        foreach (var row in model.Rows)
        {
            if (string.IsNullOrWhiteSpace(row.EmployeeCode))
                continue;

            bool isAnyChange = false;
            string actionType = "";

            foreach (var cell in row.Shifts)
            {
                if (!cell.ShiftId.HasValue)
                    continue;

                DateTime dayStart = cell.Date.Date;
                DateTime dayEnd = dayStart.AddDays(1);

                var existing = _context.EmployeeShifts.FirstOrDefault(x =>
                    x.EmployeeId == row.EmployeeId &&
                    x.CompanyId == model.CompanyId &&
                    x.LocationId == model.LocationId &&
                    x.ShiftDate >= dayStart &&
                    x.ShiftDate < dayEnd
                );

                if (existing == null)
                {
                    // ✅ INSERT
                    _context.EmployeeShifts.Add(new EmployeeShift
                    {
                        EmployeeId = row.EmployeeId,
                        ShiftDate = dayStart,
                        ShiftId = cell.ShiftId.Value,
                        CompanyId = model.CompanyId,
                        LocationId = model.LocationId,
                        CreatedDate = DateTime.Now
                    });

                    isAnyChange = true;
                    actionType = "INSERT";
                }
                else if (existing.ShiftId != cell.ShiftId.Value)
                {
                    // ✅ UPDATE
                    existing.ShiftId = cell.ShiftId.Value;
                    isAnyChange = true;
                    actionType = "UPDATE";
                }
            }

            // 🔔 ONE NOTIFICATION PER EMPLOYEE
            if (isAnyChange && !notifiedEmployees.Contains(row.EmployeeId))
            {
                notifiedEmployees.Add(row.EmployeeId);

                var emp = _context.Employees.FirstOrDefault(e => e.Id == row.EmployeeId);

                if (emp != null)
                {
                    await CreateShiftNotification(
                        emp.EmployeeCode,
                        emp.GetFullName(),
                        model.CompanyId,
                        model.LocationId,
                        actionType,
                        changedByUserId,
                        changedByUserName
                    );
                }
            }
        }

        await _context.SaveChangesAsync();

        return RedirectToAction("Index", new
        {
            model.CompanyId,
            model.LocationId,
            model.PlanType,
            model.Month,
            model.Year,
            model.WeekFromDate,
            model.Department
        });
    }



    [HttpPost]
    public IActionResult UploadExcel(IFormFile excelFile,
                                   int CompanyId,
                                   int LocationId,
                                   string PlanType,
                                   int Month,
                                   int Year)
    {
        if (excelFile == null || excelFile.Length == 0)
        {
            TempData["Error"] = "Please select Excel file";
            return RedirectToAction("Index");
        }

        var shiftDict = _context.ShiftMasters
            .Where(s => s.Ref_CompanyId == CompanyId &&
                        s.Ref_LocationId == LocationId &&
                        s.IsActive)
            .AsEnumerable()
            .GroupBy(s => s.ShiftName.Trim().ToUpper())
            .ToDictionary(g => g.Key, g => g.First().ShiftId);

        using var wb = new XLWorkbook(excelFile.OpenReadStream());
        var ws = wb.Worksheet(1);

        var dates = new List<DateTime>();
        int col = 4;

        while (!ws.Cell(1, col).IsEmpty())
        {
            if (int.TryParse(ws.Cell(1, col).GetString(), out int day))
                dates.Add(new DateTime(Year, Month, day));

            col++;
        }

        int row = 2;

        while (!ws.Cell(row, 1).IsEmpty())
        {
            string empCode = ws.Cell(row, 1).GetString().Trim();
            int empId = _context.Employees
                .Where(e => e.EmployeeCode.Trim() == empCode)
                .Select(e => e.Id)
                .FirstOrDefault();
            col = 4;

            for (int i = 0; i < dates.Count; i++)
            {
                string shiftName = ws.Cell(row, col).GetString().Trim().ToUpper();

                if (!shiftDict.ContainsKey(shiftName))
                {
                    col++;
                    continue;
                }

                DateTime shiftDate = dates[i];
                int shiftId = shiftDict[shiftName];

                var existing = _context.EmployeeShifts.FirstOrDefault(x =>
                    x.EmployeeId == empId && x.ShiftDate.Date == shiftDate.Date &&
                    x.CompanyId == CompanyId &&
                    x.LocationId == LocationId);

                if (existing == null)
                {
                    _context.EmployeeShifts.Add(new EmployeeShift
                    {
                        EmployeeId = empId,
                        ShiftDate = shiftDate,
                        ShiftId = shiftId,
                        CompanyId = CompanyId,
                        LocationId = LocationId,
                        CreatedDate = DateTime.Now
                    });
                }
                else
                {
                    existing.ShiftId = shiftId;
                }

                col++;
            }

            row++;
        }

        _context.SaveChanges();

        return RedirectToAction("Index", new
        {
            CompanyId,
            LocationId,
            PlanType,
            Month,
            Year
        });
    }


    private async Task LoadDropdowns(ShiftPlannerVM model)
    {
        var companies = await _userAccess.GetAccessibleCompaniesAsync();

        model.Companies = _context.CompanyMasters
            .Where(c => companies.Contains(c.CompanyId) && c.IsActive)
            .Select(c => new SelectListItem
            {
                Value = c.CompanyId.ToString(),
                Text = c.CompanyName
            }).ToList();

        model.Locations = model.CompanyId > 0
            ? _context.LocationMasters
                .Where(l => l.Ref_CompanyId == model.CompanyId && l.IsActive)
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName
                }).ToList()
            : new();

        model.Departments = (model.CompanyId > 0 && model.LocationId > 0)
            ? _context.Employees
                .Where(e => e.EmploymentDetails.CompanyId == model.CompanyId
                         && e.EmploymentDetails.LocationId == model.LocationId
                         && e.EmploymentDetails.Department.IsActive)
                .Select(e => new SelectListItem
                {
                    Value = e.EmploymentDetails.DepartmentId.ToString(),
                    Text = e.EmploymentDetails.Department.DepartmentName
                }).Distinct().ToList()
            : new();

        model.ActiveShifts =
            (model.CompanyId > 0 && model.LocationId > 0)
            ? _context.ShiftMasters
                .Where(s => s.Ref_CompanyId == model.CompanyId
                         && s.Ref_LocationId == model.LocationId
                         && s.IsActive)
                .Select(s => new SelectListItem
                {
                    Value = s.ShiftId.ToString(),
                    Text = s.ShiftName
                }).ToList()
            : new();

        model.Months = Enumerable.Range(1, 12)
            .Select(m => new SelectListItem
            {
                Value = m.ToString(),
                Text = new DateTime(2024, m, 1).ToString("MMMM")
            }).ToList();

        model.Years = Enumerable.Range(DateTime.Now.Year - 1, 6)
            .Select(y => new SelectListItem
            {
                Value = y.ToString(),
                Text = y.ToString()
            }).ToList();
    }


    [HttpPost]
    public async Task<IActionResult> ExportExcel(ShiftPlannerVM model)
    {
        await GenerateGrid(model);

        if (!model.Rows.Any() || !model.Dates.Any())
        {
            TempData["Error"] = "Please generate shift planner before exporting Excel.";
            return RedirectToAction("Index");
        }

        var shiftDict = _context.ShiftMasters
            .Where(s =>
                s.Ref_CompanyId == model.CompanyId &&
                s.Ref_LocationId == model.LocationId &&
                s.IsActive)
            .ToDictionary(s => s.ShiftId, s => s.ShiftName.Trim());

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Shift Planner");

        ws.Cell(1, 1).Value = "Emp Code";
        ws.Cell(1, 2).Value = "Name";
        ws.Cell(1, 3).Value = "Designation";

        int col = 4;
        foreach (var d in model.Dates)
            ws.Cell(1, col++).Value = d.ToString("dd");

        var master = wb.Worksheets.Add("MasterData");
        int mRow = 1;

        master.Cell(mRow++, 1).Value = "OFF";

        foreach (var s in shiftDict.Values.Distinct())
            master.Cell(mRow++, 1).Value = s;

        master.Visibility = XLWorksheetVisibility.VeryHidden;
        wb.NamedRanges.Add("ShiftList", master.Range(1, 1, mRow - 1, 1));

        int row = 2;
        foreach (var emp in model.Rows)
        {
            ws.Cell(row, 1).Value = emp.EmployeeCode;
            ws.Cell(row, 2).Value = emp.EmployeeName;
            ws.Cell(row, 3).Value = emp.Designation;

            col = 4;
            foreach (var cell in emp.Shifts)
            {
                var excelCell = ws.Cell(row, col);

                // HOLIDAY
                if (cell.IsHoliday)
                {
                    excelCell.Value = "HLD";
                    excelCell.Style.Fill.BackgroundColor = XLColor.LightGoldenrodYellow;
                    excelCell.Style.Font.Bold = true;
                    excelCell.Style.Protection.Locked = true;
                }
                // WEEK OFF
                else if (cell.IsOff)
                {
                    excelCell.Value = "WO";
                    excelCell.Style.Fill.BackgroundColor = XLColor.LightGray;
                    excelCell.Style.Font.Bold = true;
                    excelCell.Style.Protection.Locked = true;
                }
                // WORKING DAY
                else
                {
                    if (cell.ShiftId == 0)
                        excelCell.Value = "OFF";
                    else if (cell.ShiftId.HasValue && shiftDict.ContainsKey(cell.ShiftId.Value))
                        excelCell.Value = shiftDict[cell.ShiftId.Value];
                    else
                        excelCell.Value = "";

                    // dropdown only for working day
                    var dv = excelCell.CreateDataValidation();
                    dv.AllowedValues = XLAllowedValues.List;
                    dv.List("=ShiftList");
                    dv.InCellDropdown = true;
                }

                col++;
            }

            row++;
        }

        // ===== FORMAT =====
        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
        ws.SheetView.FreezeColumns(3);

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        stream.Position = 0;

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "ShiftPlanner.xlsx"
        );
    }

    private async Task CreateShiftNotification(
      string employeeId,
      string employeeName,
      int companyId,
      int? locationId,
      string actionType,
      string changedByUserId,
      string changedByUserName)
    {
        var notif = new Notification
        {
            Title = "Shift Change",
            Message = $"Shift {actionType} for {employeeName}",

            EmployeeId = employeeId,
            EmployeeName = employeeName,
            CompanyId = companyId,
            LocationId = locationId,

            ChangedByUserId = changedByUserId,
            ChangedByUserName = changedByUserName,

            ActionType = actionType,
            CreatedOn = DateTime.Now,
            IsRead = false
        };

        _context.Notifications.Add(notif);
        await _context.SaveChangesAsync();
    }


}