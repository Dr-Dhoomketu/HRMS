using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using System.Text.Json;

using HRMS2.Data;
using HRMS2.Models;
namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TravelReimbursementNewController : ControllerBase
    {
        private readonly HRMSDbContext _context;

        public TravelReimbursementNewController(HRMSDbContext context)
        {
            _context = context;
        }

        // ===================== LIST =====================
        [HttpGet("list")]
        public async Task<IActionResult> GetList()
        {
            string username = User.Identity?.Name ?? "";

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null) return Unauthorized();

            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            var query = _context.TravelReimbursement.AsQueryable();

            // ✅ FIX NAVIGATION PROPERTY
            if (roleName != "Admin" && roleName != "Super Admin")
            {
                query = query.Where(r =>
                    r.EmployeeId == user.Id ||
                    _context.Employees.Any(e =>
                        e.Id == r.EmployeeId &&
                        e.EmploymentDetails.ReportingManagerId == user.Id)
                );
            }

            var data = await query.ToListAsync();

            return Ok(data);
        }

        // ===================== GET SINGLE =====================
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var data = await _context.TravelReimbursement.FindAsync(id);

            if (data == null) return NotFound();

            return Ok(data);
        }

        [HttpPost("save")]
        public async Task<IActionResult> Save([FromBody] TravelReimbursement model)
        {
            try
            {
                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == model.EmployeeId);

                if (emp == null)
                    return BadRequest("Employee not found");

                model.DesignationId = emp.EmploymentDetails.DesignationId ?? 0;

                // ================= POLICY =================
                var policy = await _context.TravelPolicy.FirstOrDefaultAsync(p =>
                    p.DesignationId == model.DesignationId &&
                    p.CityCategoryId == model.CityCategoryId &&
                    p.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
                    p.Ref_LocationId == emp.EmploymentDetails.LocationId &&
                    p.EffectiveFrom <= model.FromDate &&
                    p.EffectiveTo >= model.ToDate
                );

                if (policy == null)
                    return BadRequest("No policy found");

                int days = (model.ToDate - model.FromDate).Days + 1;

                // ================= VALIDATIONS =================
                if (model.BreakfastTotalAmount > (policy.BreakfastMax ?? 0) * days)
                    return BadRequest("Breakfast exceeded");

                if (model.LunchTotalAmount > (policy.LunchMax ?? 0) * days)
                    return BadRequest("Lunch exceeded");

                if (model.DinnerTotalAmount > (policy.DinnerMax ?? 0) * days)
                    return BadRequest("Dinner exceeded");

                if (model.Lodging > (policy.StayMax ?? 0) * days)
                    return BadRequest("Lodging exceeded");

                // ================= LOCAL TRAVEL =================
                decimal localAmount = 0;

                if (!string.IsNullOrEmpty(model.VehicleType))
                {
                    decimal rate = model.VehicleType == "2W"
                        ? policy.TwoWheelerRate ?? 0
                        : policy.FourWheelerRate ?? 0;

                    localAmount = (model.TravelKM ?? 0) * 2 * rate;
                }

                model.TravelTotalAmountLocal = localAmount;

                // ================= TOTAL =================
                model.Total =
                    model.BreakfastTotalAmount +
                    model.LunchTotalAmount +
                    model.DinnerTotalAmount +
                    model.Lodging +
                    model.TravelTotalAmount +
                    model.TravelTotalAmountLocal;

                // ================= ADVANCE =================
                var advance = await _context.ExpenseAdvance
                    .Where(a =>
                        a.EmpId == model.EmployeeId &&
                        a.CityCategory == model.CityCategoryId &&
                        a.ApprovalStatus == "Approved")
                    .OrderByDescending(a => a.AppliedDate)
                    .FirstOrDefaultAsync();

                decimal adv = advance != null
                    ? ((advance.ApprovedAmount ?? 0) > 0
                        ? (advance.ApprovedAmount ?? 0)
                        : advance.RequestedAmount)
                    : 0;

                model.AdvancePaid = adv;
                model.BalanceAmount = model.Total - adv;

                // ================= INSERT / UPDATE =================
                if (model.Id == 0)
                {
                    model.ApplyDate = DateTime.Now;
                    model.ApprovalStatus = "Pending";

                    _context.TravelReimbursement.Add(model);
                }
                else
                {
                    var existing = await _context.TravelReimbursement
                        .FirstOrDefaultAsync(x => x.Id == model.Id);

                    if (existing == null) return NotFound();

                    _context.Entry(existing).CurrentValues.SetValues(model);
                }

                await _context.SaveChangesAsync();

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // ===================== APPROVE / REJECT =====================
        [HttpPost("approve")]
        public async Task<IActionResult> Approve([FromBody] ReimbursementApproveRequest data)
        {
            try
            {
                var record = await _context.TravelReimbursement
                    .FirstOrDefaultAsync(x => x.Id == data.id);

                if (record == null)
                    return NotFound();

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == User.Identity.Name);

                var role = await _context.Roles
                    .FirstOrDefaultAsync(r => r.RoleID == user.RoleId);

                var emp = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                    .FirstOrDefaultAsync(e => e.Id == record.EmployeeId);

                var config = await _context.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId == 123 &&
                    c.IsActive
                );

                var approvers = JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                // SAVE HISTORY
                var history = new TravelReimbursementApprovalHistory
                {
                    TravelReimbursementId = record.Id,
                    ApproverRoleId = role.RoleID,
                    ApprovedBy = user.Id,
                    Status = data.status,
                    Remarks = data.remarks,
                    ApprovedDate = DateTime.Now
                };

                _context.TravelReimbursementApprovalHistory.Add(history);

                if (data.status == "Rejected")
                {
                    record.ApprovalStatus = "Rejected";
                }
                else
                {
                    record.ApprovalStatus = "Approved";
                }

                await _context.SaveChangesAsync();

                return Ok(new { success = true });
            }
            catch
            {
                return BadRequest();
            }
        }

        // ===================== GET ADVANCE =====================
        [HttpGet("advance")]
        public async Task<IActionResult> GetAdvance(int empId, int cityCategoryId)
        {
            var advance = await _context.ExpenseAdvance
                .Where(a =>
                    a.EmpId == empId &&
                    a.CityCategory == cityCategoryId &&
                    a.ApprovalStatus == "Approved")
                .OrderByDescending(a => a.AppliedDate)
                .FirstOrDefaultAsync();

            decimal adv = advance != null
                ? ((advance.ApprovedAmount ?? 0) > 0
                    ? (advance.ApprovedAmount ?? 0)
                    : advance.RequestedAmount)
                : 0;

            return Ok(adv);
        }
    }

    // ===================== DTO =====================
    public class ReimbursementApproveRequest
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
}