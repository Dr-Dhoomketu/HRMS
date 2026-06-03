using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HRMS2.Data;
using HRMS2.Models;
namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LeaveApplyApiController : ControllerBase
    {
        private readonly HRMSDbContext _db;

        public LeaveApplyApiController(HRMSDbContext context)
        {
            _db = context;
        }
        [HttpGet("Employeelist")]
        public async Task<IActionResult> GetEmployees(string roleName, string empCode = null, int? locationId = null)
        {
            List<Employee> employees = new();

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employees = await _db.Employees
                    .Where(e => e.Status == "Active")
                    .ToListAsync();
            }
            else if (roleName == "HR")
            {
                employees = await _db.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e => e.EmploymentDetails.LocationId == locationId && e.Status == "Active")
                    .ToListAsync();
            }
            else if (roleName == "Supervisor")
            {
                employees = await _db.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e =>
                        e.Status == "Active" &&
                        (e.EmployeeCode == empCode ||
                         e.EmploymentDetails.ReportingManager.EmployeeCode == empCode))
                    .ToListAsync();
            }
            else
            {
                employees = await _db.Employees
                    .Where(e => e.EmployeeCode == empCode && e.Status == "Active")
                    .ToListAsync();
            }

            return Ok(employees.Select(e => new
            {
                e.EmployeeCode,
                Name = e.FirstName + " " + e.LastName
            }));
        }
        [HttpGet("Emplist")]
        public async Task<IActionResult> GetEmployees()
        {
            string loggedUsername = User.Identity?.Name ?? "";

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == loggedUsername);
            if (user == null)
                return Unauthorized("User not found");


            var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            var emp = await _db.Employees
                .Include(e => e.EmploymentDetails) // ✅ FIXED
                .FirstOrDefaultAsync(e => e.EmployeeCode == user.Username);

            string empCode = emp?.EmployeeCode ?? "";
            int? locationId = emp?.EmploymentDetails?.LocationId; // ✅ FIXED

            List<Employee> employees = new();

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employees = await _db.Employees
                    .Where(e => e.Status == "Active")
                    .ToListAsync();
            }
            else if (roleName == "HR")
            {
                employees = await _db.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e => e.EmploymentDetails.LocationId == locationId && e.Status == "Active")
                    .ToListAsync();
            }
            else if (roleName == "Supervisor")
            {
                employees = await _db.Employees
                    .Include(e => e.EmploymentDetails)
                    .Where(e =>
                        e.Status == "Active" &&
                        (e.EmployeeCode == empCode ||
                         e.EmploymentDetails.ReportingManager.EmployeeCode == empCode))
                    .ToListAsync();
            }
            else
            {
                employees = await _db.Employees
                    .Where(e => e.EmployeeCode == empCode && e.Status == "Active")
                    .ToListAsync();
            }

            return Ok(employees.Select(e => new
            {
                e.EmployeeCode,
                Name = e.FirstName + " " + e.LastName
            }));
        }

        

        [HttpGet("balance/{empCode}")]
        public async Task<IActionResult> GetLeaveBalanceByEmpCode(int empCode)
        {
            var balances = await _db.LeaveBalanceDetails
                .Where(lb => lb.EmployeeId == empCode)
                .Select(lb => new
                {
                    LeaveName = _db.LookupDetails
                        .Where(ld => ld.Id == lb.LeaveDetailId)
                        .Select(ld => ld.DetailName)
                        .FirstOrDefault(),
                    lb.LeaveCount
                })
                .ToListAsync();

            if (!balances.Any())
                return NotFound("No balance found");

            return Ok(balances);
        }
        [HttpGet("list")]
        public async Task<IActionResult> GetLeaveList(int employeeCode)
        {
            var leaves = await _db.LeaveApply
                .Where(x => x.EmployeeID == employeeCode)
                .OrderByDescending(x => x.StartDate)
                .ToListAsync();

            return Ok(leaves);
        }



        //lookup leaves type

        [HttpGet("leave-types")]
        public async Task<IActionResult> GetLeaveTypes()
        {
            try
            {
                var leaveTypes = await _db.LookupDetails
                    .Join(_db.Lookups,
                        d => d.RefLookupId,
                        l => l.id,
                        (d, l) => new { d, l })
                    .Where(x => x.l.LookupName == "LeaveType" && x.d.Status == true)
                    .Select(x => new
                    {
                        Id = x.d.Id,
                        Name = x.d.DetailName
                    })
                    .ToListAsync();

                return Ok(leaveTypes);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        //Upsert for leave
        [HttpPost("upsert-leave")]
        public async Task<IActionResult> UpsertLeave([FromBody] LeaveApply model)
        {
            try
            {
                if (model == null)
                    return BadRequest("Invalid request");

                //  Get Employee
                var emp = await _db.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(x => x.Id == model.EmployeeID);

                if (emp?.EmploymentDetails == null)
                    return BadRequest("Employment details not found");

                int leaveLookupId = model.LeaveTypeID;
                int categoryId = emp.EmploymentDetails.EmployeeCategoryId ?? 0;

                //  Policy Check
                var policy = await _db.LeaveMasters.FirstOrDefaultAsync(x =>
                    x.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
                    x.Ref_LocationId == emp.EmploymentDetails.LocationId &&
                    x.Ref_CategoryId == categoryId &&
                    x.LeaveName == leaveLookupId &&
                    x.IsActive);

                if (policy == null)
                    return BadRequest("Leave policy not found");

                //  Check if UPDATE or CREATE
                var existingLeave = await _db.LeaveApply
                    .FirstOrDefaultAsync(x => x.id == model.id);

                //  Do not allow editing approved leave
                if (existingLeave != null && existingLeave.ApprovalStatus == "Approved")
                    return BadRequest("Approved leave cannot be modified");

                //  Overlapping Check (exclude current record if update)
                bool existsSameDate = await _db.LeaveApply
                    .AnyAsync(x => x.EmployeeID == emp.Id &&
                                   x.id != model.id &&
                                   x.ApprovalStatus != "Rejected" &&
                                   (model.StartDate <= x.EndDate && model.EndDate >= x.StartDate));

                if (existsSameDate)
                    return BadRequest("Leave already applied for same/overlapping dates");

                //  Clubbing Check
                var lastLeave = await _db.LeaveApply
                    .Where(x => x.EmployeeID == emp.Id && x.id != model.id)
                    .OrderByDescending(x => x.EndDate)
                    .FirstOrDefaultAsync();

                if (lastLeave != null && policy.ClubbingOfLeaves == false)
                {
                    if (!string.IsNullOrEmpty(policy.LeaveType))
                    {
                        var restrictedIds = policy.LeaveType.Split(',').Select(int.Parse).ToList();

                        if (restrictedIds.Contains(lastLeave.LeaveTypeID))
                            return BadRequest("This leave cannot be clubbed with last leave");
                    }
                }

                // Duration
                double totalDays = (model.EndDate - model.StartDate).TotalDays + 1;
                double newDuration = model.DayType == "Half" ? totalDays * 0.5 : totalDays;

                if (model.DayType == "Half" && !policy.HalfDayApplicable)
                    return BadRequest("Half-day leave not allowed");

                if (policy.MaxLeavesOneTime.HasValue &&
                    (decimal)newDuration > policy.MaxLeavesOneTime.Value)
                    return BadRequest($"Max allowed: {policy.MaxLeavesOneTime}");

                //  Balance
                var balance = await _db.LeaveBalanceDetails
                    .FirstOrDefaultAsync(x => x.EmployeeId == emp.Id &&
                                             x.LeaveDetailId == leaveLookupId);

                if (balance == null)
                {
                    balance = new LeaveBalanceDetail
                    {
                        EmployeeId = emp.Id,
                        EmpName = (emp.FirstName + " " + emp.MiddleName + " " + emp.LastName).Trim(),
                        LeaveDetailId = leaveLookupId,
                        LeaveCount = 0
                    };
                    _db.LeaveBalanceDetails.Add(balance);
                }

                // UPDATE CASE
                if (existingLeave != null)
                {
                    // revert old duration
                    balance.LeaveCount += (decimal)existingLeave.Duration;
                }

                decimal available = balance.LeaveCount;

                if (!policy.NegativeBalanceAllow && newDuration > (double)available)
                    return BadRequest($"Insufficient balance. Available: {available}");

                // deduct new duration
                balance.LeaveCount -= (decimal)newDuration;

                if (!policy.NegativeBalanceAllow && balance.LeaveCount < 0)
                    balance.LeaveCount = 0;

                // SAVE (CREATE or UPDATE)
                if (existingLeave == null)
                {
                    //  CREATE
                    model.EmployeeName = (emp.FirstName + " " + emp.MiddleName + " " + emp.LastName).Trim();
                    model.Duration = newDuration;
                    model.ApprovalStatus = "Pending";

                    _db.LeaveApply.Add(model);
                }
                else
                {
                    // UPDATE
                    existingLeave.LeaveTypeID = model.LeaveTypeID;
                    existingLeave.StartDate = model.StartDate;
                    existingLeave.EndDate = model.EndDate;
                    existingLeave.DayType = model.DayType;
                    existingLeave.HalfDayType = model.HalfDayType;
                    existingLeave.Reason = model.Reason;
                    existingLeave.Duration = newDuration;

                    _db.LeaveApply.Update(existingLeave);
                }

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = existingLeave == null
                        ? "Leave applied successfully"
                        : "Leave updated successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        //approve/reject
        public class ApproveRejectRequest
        {
            public int Id { get; set; }
            public string Status { get; set; }   // Approved / Rejected
            public string Remarks { get; set; }
        }
        public class ApproveRequest
        {
            public int Id { get; set; }
            public string Status { get; set; } // Approved / Rejected
            public string? Remarks { get; set; }
        }
        private class ApproverRoleLevel
        {
            public int RoleID { get; set; }
            public int Level { get; set; }
        }
        [HttpPost("approve-reject")]
        public async Task<IActionResult> ApproveReject([FromBody] ApproveRequest data)
        {
            try
            {
                if (data == null || data.Id == 0)
                    return BadRequest("Invalid request");

                // 🔹 Get Leave
                var leave = await _db.LeaveApply.FindAsync(data.Id);
                if (leave == null)
                    return NotFound("Leave not found");

                // 🔹 Logged-in user
                string loggedUsername = User.Identity?.Name ?? "";

                var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == loggedUsername);
                if (user == null)
                    return Unauthorized("User not found");

                var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

                // 🔹 Employee
                var emp = await _db.Employees
                    .Include(e => e.EmploymentDetails) 
                    .FirstOrDefaultAsync(e => e.Id == leave.EmployeeID);

                if (emp?.EmploymentDetails == null)
                    return BadRequest("Employment details missing");

                // 🔹 Approval Config
                var config = await _db.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId == 59 &&
                    c.IsActive);

                if (config == null)
                    return BadRequest("Approval configuration not found");

                var approvers = System.Text.Json.JsonSerializer
                    .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null || !approvers.Any())
                    return BadRequest("Approvers not configured");

                //  REJECT CASE
                if (data.Status == "Rejected")
                {
                    var balance = await _db.LeaveBalanceDetails.FirstOrDefaultAsync(x =>
                        x.EmployeeId== leave.EmployeeID &&
                        x.LeaveDetailId == leave.LeaveTypeID);

                    if (balance != null)
                        balance.LeaveCount += (decimal)leave.Duration;

                    leave.ApprovalStatus = "Rejected";
                }
                else // APPROVE
                {
                    var history = await _db.LeaveApprovalHistory
                        .Where(x => x.LeaveId == leave.id)
                        .ToListAsync();

                    bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

                    if (sameLevel)
                    {
                        leave.ApprovalStatus = "Approved";
                    }
                    else
                    {
                        var approvedLevels = history
                            .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
                            .Distinct()
                            .ToList();

                        int maxLevel = approvers.Max(a => a.Level);

                        leave.ApprovalStatus =
                            approvedLevels.Count + 1 >= maxLevel ? "Approved" : "Pending";
                    }
                }

                // 🔹 Update Leave
                leave.ApproverRemarks = data.Remarks;
                leave.ApprovalDate = DateTime.Now;

                // 🔹 Insert History
                _db.LeaveApprovalHistory.Add(new LeaveApprovalHistory
                {
                    LeaveId = leave.id,
                    ApproverUserId = user.Id,
                    ApproverRoleId = user.RoleId,
                    ApproverRoleName = role?.RoleName,
                    Action = data.Status,
                    Remarks = data.Remarks,
                    ActionDate = DateTime.UtcNow
                });

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Leave {data.Status} successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        //list api 

        [HttpGet("leave-list")]
        public async Task<IActionResult> GetLeaveLists(string status = "All")
        {
            try
            {
                string loggedUsername = User.Identity?.Name ?? "";

                var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == loggedUsername);
                if (user == null)
                    return Unauthorized("User not found");

                var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);
                string roleName = role?.RoleName ?? "";

                List<LeaveApply> leaves = new();

                // 🔹 ROLE BASED DATA
                if (roleName == "Admin" || roleName == "Super Admin")
                {
                    leaves = await _db.LeaveApply.ToListAsync();
                }
                else if (roleName == "HR")
                {
                    leaves = await _db.LeaveApply
                        .Where(l => _db.Employees.Any(e =>
                            e.Id == l.EmployeeID &&
                            e.EmploymentDetails != null &&
                            e.EmploymentDetails.LocationId == user.Locationid))
                        .ToListAsync();
                }
                else
                {
                    leaves = await _db.LeaveApply
                        .Where(l =>
                            l.EmployeeID == user.Id ||
                            _db.Employees.Any(e =>
                                e.Id == l.EmployeeID &&
                                e.EmploymentDetails.ReportingManager.EmployeeCode == loggedUsername))
                        .ToListAsync();
                }

                // 🔹 CAN APPROVE LOGIC
                foreach (var leave in leaves)
                {
                    leave.CanApprove = false;

                    if (leave.EmployeeID == user.Id)
                        continue;

                    if (leave.ApprovalStatus != "Pending")
                        continue;

                    var emp = await _db.Employees
                        .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.ReportingManager)
                        .FirstOrDefaultAsync(e => e.Id == leave.EmployeeID);

                    if (emp?.EmploymentDetails == null)
                        continue;

                    var config = await _db.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                        c.CompanyId == emp.EmploymentDetails.CompanyId &&
                        c.LocationId == emp.EmploymentDetails.LocationId &&
                        c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                        c.ApprovalTypeId == 59 &&
                        c.IsActive);

                    if (config == null)
                        continue;

                    var approvers = System.Text.Json.JsonSerializer
                        .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                    if (approvers == null)
                        continue;

                    var myRole = approvers.FirstOrDefault(a => a.RoleID == user.RoleId);
                    if (myRole == null)
                        continue;

                    var history = await _db.LeaveApprovalHistory
                        .Where(h => h.LeaveId == leave.id)
                        .ToListAsync();

                    bool sameLevel = approvers.Select(a => a.Level).Distinct().Count() == 1;

                    if (sameLevel)
                    {
                        if (!history.Any())
                            leave.CanApprove = true;

                        continue;
                    }

                    var approvedLevels = history
                        .Select(h => approvers.First(a => a.RoleID == h.ApproverRoleId).Level)
                        .Distinct()
                        .ToList();

                    int lowestLevel = approvers.Min(a => a.Level);

                    if (!approvedLevels.Any())
                    {
                        if (myRole.Level == lowestLevel)
                            leave.CanApprove = true;

                        continue;
                    }

                    int highestApproved = approvedLevels.Max();

                    int nextLevel = approvers
                        .Where(a => a.Level > highestApproved)
                        .Select(a => a.Level)
                        .OrderBy(x => x)
                        .FirstOrDefault();

                    if (myRole.Level == nextLevel)
                        leave.CanApprove = true;
                }

                // 🔹 STATUS FILTER
                if (!string.IsNullOrEmpty(status) && status != "All")
                {
                    leaves = leaves.Where(x => x.ApprovalStatus == status).ToList();
                }

                // 🔹 EXTRA DATA (Department + Leave Type)
                var departments = await _db.DepartmentMasters.ToListAsync();
                var leaveTypes = await _db.LookupDetails.ToListAsync();

                var result = leaves.Select(l => new
                {
                    l.id,
                    l.EmployeeID,
                    l.EmployeeName,
                    l.StartDate,
                    l.EndDate,
                    l.Duration,
                    l.DayType,
                    l.ApprovalStatus,
                    l.Reason,
                    l.CanApprove,

                    DepartmentName = departments
                        .FirstOrDefault(d => d.DepartmentId == l.DepartmentID)?.DepartmentName,

                    LeaveTypeName = leaveTypes
                        .FirstOrDefault(t => t.Id == l.LeaveTypeID)?.DetailName
                });

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}