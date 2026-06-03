using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Reflection.Emit;
using HRMS2.Data;
using HRMS2.Models;
namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AttendanceNewController : ControllerBase
    {
        private readonly HRMSDbContext _context;

        public AttendanceNewController(HRMSDbContext context)
        {
            _context = context;
        }
        [HttpGet("attendance-grid")]
        public IActionResult GetAttendanceGrid(
    string type,
    DateTime? date,
    int? month,
    int? year)
        {
            try
            {
                DateTime startDate;
                DateTime endDate;

                // 🔹 1. Decide date range
                if (type?.ToLower() == "daily")
                {
                    startDate = date ?? DateTime.Today;
                    endDate = startDate;
                }
                else if (type?.ToLower() == "weekly")
                {
                    startDate = date ?? DateTime.Today;
                    endDate = startDate.AddDays(6);
                }
                else // monthly
                {
                    int m = month ?? DateTime.Today.Month;
                    int y = year ?? DateTime.Today.Year;

                    startDate = new DateTime(y, m, 1);
                    endDate = startDate.AddMonths(1).AddDays(-1);
                }

                // 🔹 2. Get employees
                var employees = _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e => e.Status == "Active"
                             && e.EmploymentDetails != null)
                    .Select(e => new
                    {
                        e.Id,   
                        e.EmployeeCode,
                        Name = e.FirstName + " " + e.LastName
                    })
                    .ToList();

                // 🔹 3. Get attendance
                var attendance = _context.Attendance
                    .Where(a => a.ADate >= startDate && a.ADate <= endDate)
                    .ToList();

                // 🔹 4. Build response (IMPORTANT 🔥)
                var result = new List<object>();

                foreach (var emp in employees)
                {
                    var empData = new Dictionary<string, string>();

                    for (DateTime d = startDate; d <= endDate; d = d.AddDays(1))
                    {
                        string key = d.ToString("dd-MM-yyyy");

                        var record = attendance.FirstOrDefault(a =>
                            a.EmployeeId == emp.Id &&
                            a.ADate.Date == d.Date);

                        // empData[key] = record?.Status ?? "";
                        empData[key] = record != null
     ? $"{record.Status} | In: {record.InTime?.ToString("HH:mm")} | Out: {record.OutTime?.ToString("HH:mm")}"
     : "";
                    }

                    result.Add(new
                    {
                        empCode = emp.EmployeeCode,
                        empName = emp.Name,
                        statusPerDay = empData
                    });
                }

                return Ok(new
                {
                    success = true,
                    type,
                    startDate,
                    endDate,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    error = ex.Message
                });
            }
        }

        [HttpGet("attendance-by-date")]
        public IActionResult GetAttendanceByDate(DateTime date)
        {
            try
            {
                DateTime startDate = date.Date;

                // 🔹 1. Get employees with Location
                var employees = _context.Employees
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Location)
                    .Where(e => e.Status == "Active"
                             && e.EmploymentDetails != null)
                    .Select(e => new
                    {
                        e.Id,
                        e.EmployeeCode,
                        Name = e.FirstName + " " + e.LastName,
                        Location = e.EmploymentDetails.Location.LocationName
                    })
                    .ToList();

                // 🔹 2. Get attendance
                var attendance = _context.Attendance
                    .Where(a => a.ADate.Date == date.Date)
                    .ToList();

                // 🔹 3. Build response
                var result = employees.Select(emp =>
                {
                    var record = attendance.FirstOrDefault(a =>
                        a.EmployeeId == emp.Id);

                    return new
                    {
                        empId = emp.Id,
                        empCode = emp.EmployeeCode,
                        empName = emp.Name,
                        location = emp.Location,   // ✅ added
                        date = date.ToString("dd-MM-yyyy"),

                        status = record?.Status ?? "",
                        inTime = record?.InTime?.ToString("HH:mm"),
                        outTime = record?.OutTime?.ToString("HH:mm")
                    };
                }).ToList();

                return Ok(new
                {
                    success = true,
                    date = startDate,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    error = ex.Message
                });
            }
        }
        [HttpGet("attendance-by-date-emp")]
        public IActionResult GetAttendanceByDateEmp(DateTime date, int? empId = null)
        {
            try
            {
                DateTime startDate = date.Date;

                // 🔹 1. Get employees with filter + Location
                var employees = _context.Employees
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Location)
                    .Where(e => e.Status == "Active"
                             && e.EmploymentDetails != null
                             && (empId == null || e.Id == empId))
                    .Select(e => new
                    {
                        e.Id,
                        e.EmployeeCode,
                        Name = e.FirstName + " " + e.LastName,
                        Location = e.EmploymentDetails.Location.LocationName
                    })
                    .ToList();

                var empIds = employees.Select(e => e.Id).ToList();

                // 🔹 2. Get attendance (optimized)
                var attendance = _context.Attendance
                    .Where(a => a.ADate.Date == date.Date
                             && empIds.Contains(a.EmployeeId))
                    .ToList();

                // 🔹 3. Build response
                var result = employees.Select(emp =>
                {
                    var record = attendance.FirstOrDefault(a =>
                        a.EmployeeId == emp.Id);

                    return new
                    {
                        empId = emp.Id,
                        empCode = emp.EmployeeCode,
                        empName = emp.Name,
                        location = emp.Location,   // ✅ added
                        date = date.ToString("dd-MM-yyyy"),

                        status = record?.Status ?? "",
                        inTime = record?.InTime?.ToString("HH:mm"),
                        outTime = record?.OutTime?.ToString("HH:mm")
                    };
                }).ToList();

                return Ok(new
                {
                    success = true,
                    date = startDate,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    error = ex.Message
                });
            }
        }

        [HttpGet("attendance-monthly-by-id")]
        public IActionResult GetMonthlyAttendanceById(
            int employeeId,
            int month,
            int year
        )
        {
            try
            {
                // 🔹 1. Get Employee
                var employee = _context.Employees
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Location)
                    .Where(e => e.Id == employeeId && e.Status == "Active")
                    .Select(e => new
                    {
                        e.Id,
                        e.EmployeeCode,
                        Name = e.FirstName + " " + e.LastName,
                        Location = e.EmploymentDetails != null
                            ? e.EmploymentDetails.Location.LocationName
                            : ""
                    })
                    .FirstOrDefault();

                if (employee == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "Employee not found"
                    });
                }

                // 🔹 2. Date range
                DateTime startDate = new DateTime(year, month, 1);
                DateTime endDate = startDate.AddMonths(1).AddDays(-1);

                // 🔹 3. Get Attendance
                var attendance = _context.Attendance
                    .Where(a => a.EmployeeId == employeeId
                             && a.ADate >= startDate
                             && a.ADate <= endDate)
                    .ToList();

                // 🔹 4. Build Full Month Data (1–31)
                var result = new Dictionary<string, object>();

                for (DateTime d = startDate; d <= endDate; d = d.AddDays(1))
                {
                    string key = d.ToString("dd-MM-yyyy");

                    var record = attendance.FirstOrDefault(a =>
                        a.ADate.Date == d.Date);

                    result[key] = record != null
                        ? new
                        {
                            status = record.Status,
                            inTime = record.InTime?.ToString("HH:mm"),
                            outTime = record.OutTime?.ToString("HH:mm"),
                            location = record.Location
                        }
                        : new
                        {
                            status = "",
                            inTime = "",
                            outTime = "",
                            location = ""
                        };
                }

                // 🔹 5. Final Response
                return Ok(new
                {
                    success = true,
                    empId = employee.Id,
                    empCode = employee.EmployeeCode,
                    empName = employee.Name,
                    empLocation = employee.Location,
                    month,
                    year,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    error = ex.Message
                });
            }
        }
        [HttpGet("attendance-grid-Emp")]

        public IActionResult GetAttendanceGrids(
    string type,
    DateTime? date,
    int? month,
    int? year,
    string empCode = null   
)
        {
            try
            {
                DateTime startDate;
                DateTime endDate;

                //  Decide date range
                if (type?.ToLower() == "daily")
                {
                    startDate = date ?? DateTime.Today;
                    endDate = startDate;
                }
                else if (type?.ToLower() == "weekly")
                {
                    startDate = date ?? DateTime.Today;
                    endDate = startDate.AddDays(6);
                }
                else // monthly
                {
                    int m = month ?? DateTime.Today.Month;
                    int y = year ?? DateTime.Today.Year;

                    startDate = new DateTime(y, m, 1);
                    endDate = startDate.AddMonths(1).AddDays(-1);
                }

                //2. Get employees (FILTER BY empCode if provided)
                var employeesQuery = _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e => e.Status == "Active"
                             && e.EmploymentDetails != null);

                if (!string.IsNullOrEmpty(empCode))
                {
                    employeesQuery = employeesQuery
                        .Where(e => e.EmployeeCode == empCode);
                }

                var employees = employeesQuery
                    .Select(e => new
                    { e.Id,
                        e.EmployeeCode,
                        Name = e.FirstName + " " + e.LastName
                    })
                    .ToList();

                // 3. Get attendance 
                var attendanceQuery = _context.Attendance
                    .Where(a => a.ADate >= startDate && a.ADate <= endDate);

                if (!string.IsNullOrEmpty(empCode))
                {
                    attendanceQuery = attendanceQuery
    .Where(a => _context.Employees
        .Any(emp => emp.Id == a.EmployeeId && emp.EmployeeCode == empCode));
                }

                var attendance = attendanceQuery.ToList();

                // 🔹 4. Build response
                var result = new List<object>();

                foreach (var emp in employees)
                {
                    var empData = new Dictionary<string, string>();

                    for (DateTime d = startDate; d <= endDate; d = d.AddDays(1))
                    {
                        string key = d.ToString("dd-MM-yyyy");

                        var record = attendance.FirstOrDefault(a =>
                           a.EmployeeId == emp.Id &&
                            a.ADate.Date == d.Date);

                        //empData[key] = record?.Status ?? "";
                        empData[key] = record != null
    ? $"{record.Status} | In: {record.InTime?.ToString("HH:mm")} | Out: {record.OutTime?.ToString("HH:mm")}"
    : "";
                    }

                    result.Add(new
                    {
                        empCode = emp.EmployeeCode,
                        empName = emp.Name,
                        statusPerDay = empData
                    });
                }

                return Ok(new
                {
                    success = true,
                    type,
                    startDate,
                    endDate,
                    data = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    error = ex.Message
                });
            }
        }
        [HttpGet("employees")]
        public IActionResult GetEmployees()
        {
            var employees = _context.Employees
                .Include(e => e.EmploymentDetails)
                .Where(e => e.Status == "Active"
                         && e.EmploymentDetails != null
                         && e.EmploymentDetails.IsEligibleForOvertime)
                .Select(e => new
                {
                    e.Id,
                    e.EmployeeCode,
                    Name = e.FirstName + " " + e.LastName,
                    DepartmentId = e.EmploymentDetails.DepartmentId,
                    DesignationId = e.EmploymentDetails.DesignationId
                })
                .ToList();

            return Ok(employees);
        }

        //  GET ATTENDANCE
        [HttpGet("attendance")]
        public IActionResult GetAttendance(DateTime fromDate, DateTime toDate)
        {
            var data = _context.Attendance
                .Where(a => a.ADate >= fromDate && a.ADate <= toDate)
                .Select(a => new
                {
                    a.EmployeeId,
                    a.ADate,
                    a.Status
                })
                .ToList();

            return Ok(data);
        }
      

        [HttpPost("save-attendance")]
        public IActionResult SaveAttendance([FromBody] AttendanceRequestDto request)
        {
            try
            {
                if (request == null || request.Data == null || request.Data.Count == 0)
                    return BadRequest("No data received");

                string userId = request.UserId.ToString();

                var allDates = request.Data
                    .SelectMany(e => e.Value.Keys)
                    .Distinct()
                    .ToList();

                var parsedDates = allDates
                    .Select(d => DateTime.TryParseExact(d, "dd-MM-yyyy",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTime dt) ? dt.Date : (DateTime?)null)
                    .Where(d => d.HasValue)
                    .Select(d => d.Value)
                    .ToList();

                var empCodes = request.Data.Keys.ToList();

                var empIds = empCodes
                    .Select(x => Convert.ToInt32(x))
                    .ToList();

                var existingRecords = _context.Attendance
                    .Where(a => empIds.Contains(a.EmployeeId)
                             && parsedDates.Contains(a.ADate.Date))
                    .ToList();
                var newRecords = new List<Attendance>();

                foreach (var emp in request.Data)
                {
                    foreach (var day in emp.Value)
                    {
                        DateTime date;

                        if (!DateTime.TryParseExact(day.Key, "dd-MM-yyyy",
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.None, out date))
                            continue;

                        var status = day.Value?.Status?.Trim();
                        var location = day.Value?.Location;
                        var faceId = day.Value?.FaceID;

                        if (string.IsNullOrWhiteSpace(status))
                            continue;

                        // ✅ Convert Time
                        TimeOnly? inTime = null;
                        TimeOnly? outTime = null;

                        if (!string.IsNullOrEmpty(day.Value.InTime))
                        {
                            if (TimeOnly.TryParse(day.Value.InTime, out var parsedIn))
                                inTime = parsedIn;
                        }

                        if (!string.IsNullOrEmpty(day.Value.OutTime))
                        {
                            if (TimeOnly.TryParse(day.Value.OutTime, out var parsedOut))
                                outTime = parsedOut;
                        }

                        var existing = existingRecords
                            .FirstOrDefault(a =>
                                a.EmployeeId == Convert.ToInt32(emp.Key) &&
                                a.ADate.Date == date.Date);

                        if (existing != null)
                        {
                            // UPDATE
                            existing.Status = status;
                            existing.InTime = inTime;
                            existing.OutTime = outTime;
                            existing.Location = location;
                            existing.FaceID = faceId;   

                            existing.ModifiedDate = DateTime.Now;
                            existing.ModifiedBy = request.UserId;
                        }
                        else
                        {
                            // INSERT
                            newRecords.Add(new Attendance
                            {
                                EmployeeId = Convert.ToInt32(emp.Key),
                                ADate = date,
                                Status = status,
                                InTime = inTime,
                                OutTime = outTime,
                                Location = location,
                                FaceID = faceId,
                                CreatedDate = DateTime.Now,
                                CreatedBy = request.UserId
                            });
                        }
                    }
                }

                if (newRecords.Any())
                    _context.Attendance.AddRange(newRecords);

                _context.SaveChanges();

                return Ok(new
                {
                    success = true,
                    message = "Attendance saved successfully (Upsert)"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    error = ex.Message
                });
            }
        }


        public class AttendanceDayDto
        {
            public string Status { get; set; }
            public string? InTime { get; set; }
            public string? OutTime { get; set; }
            public string? Location { get; set; }
            public string? FaceID { get; set; }   

        }

        public class AttendanceRequestDto
        {
            public int UserId { get; set; }

            public Dictionary<string, Dictionary<string, AttendanceDayDto>> Data { get; set; }
        }

    }

}
