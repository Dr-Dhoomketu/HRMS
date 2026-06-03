
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using System.Text.Json;
using HRMS2.Data;
using HRMS2.Models;
namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExpenseNewController : ControllerBase
    {
        private readonly HRMSDbContext _context;

        public ExpenseNewController(HRMSDbContext context)
        {
            _context = context;
        }

        // ===================== GET LIST =====================
        [HttpGet("list")]
        public async Task<IActionResult> GetList()
        {
            string username = User.Identity?.Name ?? "";

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null) return Unauthorized();

            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            var query = _context.ExpenseAdvance.AsQueryable();

            if (roleName != "Admin" && roleName != "Super Admin")
            {
                query = query.Where(x =>
                    x.EmpId == user.Id ||
                    _context.Employees.Any(e =>
                        e.Id == x.EmpId &&
                        e.EmploymentDetails.ReportingManagerId == user.Id)
                );
            }

            var data = await query.ToListAsync();

            return Ok(data);
        }

      

        // ===================== CREATE / UPDATE =====================
        [HttpPost("save")]
        public async Task<IActionResult> Save([FromBody] ExpenseAdvance model)
        {
            try
            {
                string username = User.Identity?.Name ?? "";

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
                if (user == null) return Unauthorized();

                int userId = user.Id;

                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == model.EmpId);

                if (emp == null)
                    return BadRequest("Employee not found");

                model.Designation = emp.EmploymentDetails.DesignationId ?? 0;

                // ================= POLICY =================
                var policy = await _context.TravelPolicy.FirstOrDefaultAsync(p =>
                    p.DesignationId == model.Designation &&
                    p.CityCategoryId == model.CityCategory &&
                    p.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
                    p.Ref_LocationId == emp.EmploymentDetails.LocationId &&
                    p.EffectiveFrom <= DateTime.Now &&
                    p.EffectiveTo >= DateTime.Now
                );

                if (policy == null)
                    return BadRequest("No policy found");

                if (model.RequestedAmount > policy.AdvanceAmount)
                    return BadRequest($"Max allowed: {policy.AdvanceAmount}");

                if (model.Id == 0)
                {
                    model.CreatedBy = userId;
                    model.CreatedDate = DateTime.Now;
                    model.ApprovalStatus = "Pending";
                    model.ApprovedAmount = 0;

                    _context.ExpenseAdvance.Add(model);
                }
                else
                {
                    var existing = await _context.ExpenseAdvance
                        .FirstOrDefaultAsync(x => x.Id == model.Id);

                    if (existing == null)
                        return NotFound();

                    existing.EmpId = model.EmpId;
                    existing.Designation = model.Designation;
                    existing.CityCategory = model.CityCategory;
                    existing.RequestedAmount = model.RequestedAmount;
                    existing.AppliedDate = model.AppliedDate;

                    existing.ModifiedBy = userId;
                    existing.ModifiedDate = DateTime.Now;

                    _context.ExpenseAdvance.Update(existing);
                }

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Saved successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // ===================== APPROVE / REJECT =====================
        [HttpPost("approve")]
        public async Task<IActionResult> Approve([FromBody] ExpenseAdvanceApproveRequest data)
        {
            try
            {
                var record = await _context.ExpenseAdvance
                    .FirstOrDefaultAsync(x => x.Id == data.id);

                if (record == null)
                    return NotFound();

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == User.Identity.Name);

                var role = await _context.Roles
                    .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

                var emp = await _context.Employees
     .Include(e => e.EmploymentDetails)
     .FirstOrDefaultAsync(e => e.Id == record.EmpId);

                var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId
                );

                var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                var history = await _context.ExpenseAdvanceApprovalHistory
                    .Where(x => x.ExpenseAdvanceId == record.Id)
                    .ToListAsync();

                if (data.status == "Rejected")
                {
                    record.ApprovalStatus = "Rejected";
                }
                else
                {
                    record.ApprovalStatus = "Approved";
                    record.ApprovedAmount = record.RequestedAmount;
                }

                await _context.SaveChangesAsync();

                return Ok(new { success = true });
            }
            catch
            {
                return BadRequest();
            }
        }

        // ===================== GET SINGLE =====================
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var record = await _context.ExpenseAdvance.FindAsync(id);

            if (record == null) return NotFound();

            return Ok(record);
        }

        // ===================== HELPER =====================
        private class ApproverRoleLevel
        {
            public int RoleID { get; set; }
            public int Level { get; set; }
        }
    }

    public class ExpenseAdvanceApproveRequests
    {
        public int id { get; set; }
        public string status { get; set; }
        public string remarks { get; set; }
    }
}