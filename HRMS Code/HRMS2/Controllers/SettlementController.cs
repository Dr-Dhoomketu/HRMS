using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;

namespace HRMS2.Controllers
{
    public class SettlementController : Controller
    {
       

        private readonly HRMSDbContext _db;
        private readonly PermissionHelper _permissionHelper;
        public SettlementController(HRMSDbContext db, PermissionHelper permissionHelper)
        {
            _db = db;
            _permissionHelper = permissionHelper;
        }
        [HttpGet]
        public async Task<IActionResult> List()
        {
            var pageId = await _db.Pages
    .Where(p => p.PageName == "Leave Settlement")
    .Select(p => p.PageID)
    .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found.");
            }

            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);
            var canMasking = await _permissionHelper.HasPermissionAsync(pageId, 7);

            if (canNoAccess)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = canMasking = true;
            }

            if (!canView)
            {
                return RedirectToAction("AccessDenied", "Login");
            }

            string loggedUsername = User.Identity?.Name ?? "";


            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == loggedUsername);
            if (user == null)
            {
                TempData["Error"] = "User not found. Please login again.";
                return RedirectToAction("Login", "Login");
            }

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleID == user.RoleId);
            if (role == null)
            {
                TempData["Error"] = "User role not found.";
                return RedirectToAction("Login", "Login");
            }

            int loggedRoleId = user.RoleId;
            string roleName = role.RoleName;

            List<VacationSettlementModel> settlements = new();


            if (roleName == "Admin" || roleName == "Super Admin")
            {
                settlements = await _db.VacationSettlementModel
                    .OrderByDescending(x => x.Id).ToListAsync();
            }
            else if (roleName == "HR")
            {
                var loc = await _db.LocationMasters.FirstOrDefaultAsync(l => l.LocationId == user.Locationid);

                if (loc?.IsGlobal == true)
                {
                    settlements = await _db.VacationSettlementModel
                        .Where(s => _db.Employees.Any(e =>
                                e.EmployeeCode == s.EmpCode &&
                                e.EmploymentDetails.CompanyId == user.CompanyId))
                        .OrderByDescending(x => x.Id)
                        .ToListAsync();
                }
                else
                {
                    settlements = await _db.VacationSettlementModel
                        .Where(s => _db.Employees.Any(e =>
                                e.EmployeeCode == s.EmpCode &&
                                e.EmploymentDetails.LocationId == user.Locationid))
                        .OrderByDescending(x => x.Id)
                        .ToListAsync();
                }
            }
            else
            {

                settlements = await _db.VacationSettlementModel
                    .Where(s =>
                        (s.EmpCode != null && s.EmpCode == loggedUsername) ||
                        _db.Employees.Any(e => e.EmploymentDetails.ReportingManager.EmployeeCode == loggedUsername && e.EmployeeCode == s.EmpCode))
                    .OrderByDescending(x => x.Id)
                    .ToListAsync();
            }


            foreach (var s in settlements)
            {
                s.CanApprove = false;


                if (s.ModifiedBy != null)
                    continue;

                var emp = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeCode == s.EmpCode);
                if (emp == null) continue;

                var config = await _db.ApprovalConfigurations.FirstOrDefaultAsync(c =>
                    c.CompanyId == emp.EmploymentDetails.CompanyId &&
                    c.LocationId == emp.EmploymentDetails.LocationId &&
                    c.EmployeeCategoryT1 == emp.EmploymentDetails.EmployeeCategoryId &&
                    c.ApprovalTypeId == 1065 &&
                    c.IsActive);

                if (config == null)
                    continue;


                var approvers = System.Text.Json.JsonSerializer
                                 .Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);

                if (approvers == null)
                    continue;

                bool isApprover = approvers.Any(a => a.RoleID == loggedRoleId);
                if (!isApprover)
                    continue;

                if (s.EmpCode == loggedUsername && isApprover)
                {
                    s.CanApprove = true;
                    continue;
                }

                s.CanApprove = true;
            }
            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(settlements);
        }



        public IActionResult Index()
        {
            string loggedUser = User.Identity?.Name ?? "";
            var user = _db.Users.FirstOrDefault(u => u.Username == loggedUser);
            if (user == null) return View();

            var emp = _db.Employees.FirstOrDefault(e => e.EmployeeCode == user.Username || e.PersonalEmail == user.Email);
            int? loggedLocationId = emp?.EmploymentDetails.LocationId;
            string loggedEmpCode = emp?.EmployeeCode ?? "";

            var role = _db.Roles.FirstOrDefault(r => r.RoleID == user.RoleId);
            string roleName = role?.RoleName ?? "";

            List<Employee> employeesList = new();

            if (roleName == "Admin" || roleName == "Super Admin")
            {
                employeesList = _db.Employees.ToList();
            }
            else if (roleName == "HR")
            {
                var loc = _db.LocationMasters.FirstOrDefault(l => l.LocationId == loggedLocationId);

                if (loc != null && loc.IsGlobal)
                {
                    var globalLocIds = _db.LocationMasters
                        .Where(l => l.IsGlobal)
                        .Select(l => l.LocationId)
                        .ToList();

                    employeesList = _db.Employees
                        .Where(e => globalLocIds.Contains(e.EmploymentDetails.LocationId))
                        .ToList();
                }
                else
                {
                    employeesList = _db.Employees
                        .Where(e => e.EmploymentDetails.LocationId == loggedLocationId)
                        .ToList();
                }
            }
            else
            {
                employeesList = _db.Employees
                    .Where(e => e.EmployeeCode == loggedEmpCode)
                    .ToList();
            }

            ViewBag.Employees = employeesList
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.EmployeeCode} - {e.FirstName} {e.LastName}"
                })
                .ToList();

            return View();
        }

        [HttpGet]
        public JsonResult GetEmployeeDetails(string empCode)
        {
            var emp = _db.Employees.FirstOrDefault(e => e.EmployeeCode == empCode);
            if (emp == null) return Json(null);

            return Json(new
            {
                name = emp.FirstName + " " + emp.LastName,
                company = emp.EmploymentDetails.CompanyId,
                location = emp.EmploymentDetails.LocationId,
                category = emp.EmploymentDetails.EmployeeCategory.CategoryName
            });
        }

        [HttpPost]
        public IActionResult Index(VacationSettlementModel model)
        {
            string loggedUser = User.Identity?.Name ?? "System";

            // Get employee again
            var emp = _db.Employees
                .FirstOrDefault(e => e.EmployeeCode == model.EmpCode);

            if (emp == null)
            {
                TempData["Error"] = "Employee not found";
                return RedirectToAction("Index");
            }

            // Get Vacation LeaveDetailId
            var vacationLeaveId = _db.LookupDetails
                .Where(x => x.DetailName == "Vacation")
                .Select(x => x.Id)
                .FirstOrDefault();

            // Get LastCreditDate
            var lastCreditDate = _db.LeaveBalanceDetails
     .Where(l =>
         l.EmployeeId == emp.Id &&
         l.LeaveDetailId == vacationLeaveId)
     .Select(l => l.LastCreditDate)
     .FirstOrDefault();

            model.FromDate = emp.EmploymentDetails.DateOfJoining.HasValue
                ? emp.EmploymentDetails.DateOfJoining.Value.ToDateTime(new TimeOnly(0, 0))
                : null;
            model.ActualDueDate = lastCreditDate;


            // ---------------- SAVE ----------------
            var settlement = new VacationSettlementModel
            {
                EmpCode = model.EmpCode,
                EmployeeName = model.EmployeeName,
                FromDate = model.FromDate,
                ToDate = model.ToDate,
                ActualDueDate = model.ActualDueDate,
                Leavedays = model.Leavedays,
                LeaveSalary = model.LeaveSalary,
                LeaveSalaryAmount = model.LeaveSalaryAmount,
                TicketCharges = model.TicketCharges,
                Total = model.Total,
                Remarks = model.Remarks,
                CreatedBy = loggedUser,
                CreatedDate = DateTime.Now,
                ApprovalStatus = "Pending"
            };

            _db.VacationSettlementModel.Add(settlement);
            _db.SaveChanges();

            TempData["Success"] = "Vacation settlement saved successfully";
            return RedirectToAction("List");
        }

        //      [HttpPost]
        //      public IActionResult Index(VacationSettlementModel model)
        //      {
        //          if (!ModelState.IsValid)
        //          {
        //              TempData["Error"] = "Please fill all required fields.";
        //              return RedirectToAction("Index");
        //          }

        //          string loggedUser = User.Identity?.Name ?? "System";

        //          var config = _db.ApprovalConfigurations.FirstOrDefault(c =>
        //    c.CompanyId == model.CompanyId &&
        //    c.LocationId == model.LocationId &&
        //    Convert.ToInt32(c.EmployeeCategoryT1) == model.CategoryId &&
        //    c.ApprovalTypeId == 1065 &&
        //    c.IsActive
        //);

        //          int finalLevel = 1;

        //          if (config != null)
        //          {
        //              var approvers = System.Text.Json.JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json);
        //              finalLevel = approvers.Max(x => x.Level);
        //          }

        //          var settlement = new VacationSettlementModel
        //          {
        //              EmpCode = model.EmpCode,
        //              EmployeeName = model.EmployeeName,
        //              CompanyId = model.CompanyId,
        //              LocationId = model.LocationId,
        //              CategoryId = model.CategoryId,
        //              VacationType = model.VacationType,
        //              ActualDueDate = model.ActualDueDate,
        //              Period = model.Period,
        //              Leavedays = model.Leavedays,
        //              LeaveSalary = model.LeaveSalary,
        //              LeaveSalaryAmount = model.LeaveSalaryAmount,
        //              TicketCharges = model.TicketCharges,
        //              Total = model.Total,
        //              Remarks = model.Remarks,
        //              IsLeaveCycleStart = model.IsLeaveCycleStart,

        //              CreatedBy = loggedUser,
        //              CreatedDate = DateTime.Now,

        //              ApprovalStatus = "Pending",
        //              CurrentApprovalLevel = 1,
        //              FinalApprovalLevel = finalLevel
        //          };

        //          _db.VacationSettlementModel.Add(settlement);
        //          _db.SaveChanges();




        //          TempData["Success"] = "Vacation settlement saved successfully!";
        //          return RedirectToAction("List");
        //      }

        [HttpPost]
        [Route("Settlement/ApproveReject")]
        public IActionResult ApproveReject([FromBody] SettlementApproveRequest data)
        {
            var settlement = _db.VacationSettlementModel.FirstOrDefault(x => x.Id == data.id);
            if (settlement == null)
                return Json(new { success = false, message = "Record not found." });

            string loggedUser = User.Identity?.Name ?? "";
            var user = _db.Users.FirstOrDefault(u => u.Username == loggedUser);
            var role = _db.Roles.FirstOrDefault(r => r.RoleID == user.RoleId);

            var emp = _db.Employees.FirstOrDefault(e => e.EmployeeCode == settlement.EmpCode);

            var config = _db.ApprovalConfigurations.FirstOrDefault(c =>
                c.CompanyId == emp.EmploymentDetails.CompanyId &&
                c.LocationId == emp.EmploymentDetails.LocationId &&
                Convert.ToInt32(c.EmployeeCategoryT1) == emp.EmploymentDetails.EmployeeCategoryId &&
                c.ApprovalTypeId == 1065 &&
                c.IsActive
            );

            var approvers = config != null
                ? System.Text.Json.JsonSerializer.Deserialize<List<ApproverRoleLevel>>(config.ApproverT1Json)
                : null;

            // =====================
            // Reject Case
            // =====================
            if (data.status == "Rejected")
            {
                settlement.ApprovalStatus = "Rejected";
                settlement.ModifiedBy = loggedUser;
                settlement.ModifiedDate = DateTime.Now;

                _db.SettlementApprovalHistory.Add(new SettlementApprovalHistory
                {
                    SettlementId = settlement.Id,
                    ApproverUsername = loggedUser,
                    ApproverRoleId = user.RoleId,
                    ApproverRoleName = role.RoleName,
                    Action = "Rejected",
                    Remarks = data.remarks,
                    ActionDate = DateTime.UtcNow
                });

                _db.SaveChanges();
                return Json(new { success = true, message = "Settlement rejected." });
            }

            // =====================
            // Approval Case (NO LEVEL CHECK)
            // =====================

            bool isApprover = approvers.Any(a => a.RoleID == user.RoleId);
            if (!isApprover)
                return Json(new { success = false, message = "You are not authorized to approve." });

            // Save history
            _db.SettlementApprovalHistory.Add(new SettlementApprovalHistory
            {
                SettlementId = settlement.Id,
                ApproverUsername = loggedUser,
                ApproverRoleId = user.RoleId,
                ApproverRoleName = role.RoleName,
                Action = "Approved",
                Remarks = data.remarks,
                ActionDate = DateTime.UtcNow
            });

            // Directly approve without level checking
            settlement.ApprovalStatus = "Approved";

            settlement.ModifiedBy = loggedUser;
            settlement.ModifiedDate = DateTime.Now;

            _db.SaveChanges();
            return Json(new { success = true, message = "Approval processed." });
        }




        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var data = await _db.VacationSettlementModel.FirstOrDefaultAsync(x => x.Id == id);
            if (data == null)
            {
                TempData["Error"] = "Record not found.";
                return RedirectToAction("List");
            }

            // Get employee list for dropdown (same as Index)
            string loggedUser = User.Identity?.Name ?? "";
            var user = _db.Users.FirstOrDefault(u => u.Username == loggedUser);

            var empList = _db.Employees
                .OrderBy(e => e.FirstName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeCode,
                    Text = $"{e.EmployeeCode} - {e.FirstName} {e.LastName}"
                })
                .ToList();

            ViewBag.Employees = empList;

            return View(data);
        }
        [HttpPost]
        public async Task<IActionResult> Edit(int id, VacationSettlementModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please fill required fields.";
                return RedirectToAction("Edit", new { id = id });
            }

            var data = await _db.VacationSettlementModel.FirstOrDefaultAsync(x => x.Id == id);
            if (data == null)
            {
                TempData["Error"] = "Record not found.";
                return RedirectToAction("List");
            }

            string loggedUser = User.Identity?.Name ?? "System";

            // UPDATE VALUES
            data.EmpCode = model.EmpCode;
            data.EmployeeName = model.EmployeeName;

            data.CompanyId = model.CompanyId;
            data.LocationId = model.LocationId;
            data.CategoryId = model.CategoryId;

            data.VacationType = model.VacationType;
            data.ActualDueDate = model.ActualDueDate;
            data.Period = model.Period;

            data.Leavedays = model.Leavedays;
            data.LeaveSalary = model.LeaveSalary;
            data.LeaveSalaryAmount = model.LeaveSalaryAmount;
            data.TicketCharges = model.TicketCharges;
            data.Total = model.Total;

            data.Remarks = model.Remarks;
            data.IsLeaveCycleStart = model.IsLeaveCycleStart;

            data.ModifiedBy = loggedUser;
            data.ModifiedDate = DateTime.Now;

            await _db.SaveChangesAsync();

            TempData["Success"] = "Settlement updated successfully!";
            return RedirectToAction("List");
        }
        //[HttpGet]
        //public async Task<IActionResult> Delete(int id)
        //{
        //    var data = await _db.VacationSettlementModel.FirstOrDefaultAsync(x => x.Id == id);
        //    if (data == null)
        //    {
        //        TempData["Error"] = "Record not found.";
        //        return RedirectToAction("List");
        //    }

        //    _db.VacationSettlementModel.Remove(data);
        //    await _db.SaveChangesAsync();

        //    TempData["Success"] = "Settlement deleted successfully!";
        //    return RedirectToAction("List");
        //}



        [HttpGet]
        public IActionResult Preview(int id)
        {
            var s = _db.VacationSettlementModel.FirstOrDefault(x => x.Id == id);
            var emp = _db.Employees.FirstOrDefault(e => e.EmployeeCode == s.EmpCode);

            if (s == null)
                return Content("No record found");

            string govtId = emp?.GovernmentIdNumber ?? "";
            string period = s.Period ?? "";

            string html = $@"
<style>
    .doc-wrapper {{
        font-family: Arial, sans-serif;
        font-size: 14px;
        color: #000;
    }}

    .doc-box {{
        border: 1px solid #000;
        padding: 10px;
    }}

    table {{
        width: 100%;
        border-collapse: collapse;
        margin-bottom: 10px;
    }}

    th, td {{
        border: 1px solid #000;
        padding: 6px;
        vertical-align: top;
    }}

    th {{
        background: #f2f2f2;
        text-align: left;
    }}

    .center {{
        text-align: center;
    }}

    .right {{
        text-align: right;
    }}

    .no-border td {{
        border: none;
        padding: 3px;
    }}

    .title {{
        font-weight: bold;
        font-size: 16px;
        text-align: center;
        margin: 5px 0;
    }}
</style>

<div class='doc-wrapper'>
<div class='doc-box'>

    <table class='no-border'>
        <tr>
            <td class='center'>
                <img src='/images/NV.png' height='50' /><br/>
                <strong>NOVELTY LOGISTICS</strong>
            </td>
        </tr>
    </table>

    <div class='title'>VACATION SETTLEMENT STATEMENT</div>
<div class='title'>{emp?.FirstName} {emp?.LastName} – {govtId}</div>
 

    <table>
        <tr>
            <th>Type of Vacation - Due Vacation</th>
        </tr>
        <tr>
            <td>Actual vacation due as on {s.ActualDueDate:dd-MM-yyyy}</td>
        </tr>
    </table>

    <table>
        <tr>
            <th colspan='2'>Vacation settlement for the period of {period}</th>
        </tr>
        <tr>
            <td>Leave salary ({s.LeaveSalary})</td>
            <td class='right'>{s.LeaveSalaryAmount:0.00}</td>
        </tr>
        <tr>
            <td>Two way air ticket charges</td>
            <td class='right'>{s.TicketCharges:0.00}</td>
        </tr>
        <tr>
            <th>Total</th>
            <th class='right'>{s.Total:0.00}</th>
        </tr>
    </table>

    <table>
        <tr>
            <th>Remarks</th>
        </tr>
        <tr>
<td>{s.Remarks?.Replace("\n", "<br/>")}</td>
        </tr>
    </table>

</div>
</div>";

            return Content(html, "text/html");
        }

        public async Task<JsonResult> GetSettlementDates(int empId)
        {
            if (empId <= 0)
                return Json(null);

            DateOnly? doj = await _db.Employees
                .Where(e => e.Id == empId)
                .Select(e => e.EmploymentDetails.DateOfJoining)
                .FirstOrDefaultAsync();

            if (doj == null)
                return Json(null);

            string dojString = doj?.ToString("yyyy-MM-dd") ?? string.Empty;

            var vacationLeaveId = await _db.LookupDetails
                .Where(l => l.DetailName == "Vacation Leave")
                .Select(l => l.Id)
                .FirstOrDefaultAsync();

            var lastCreditDate = await _db.LeaveBalanceDetails
                .Where(l => l.EmployeeId == empId &&
                            l.LeaveDetailId == vacationLeaveId)
                .Select(l => l.LastCreditDate)
                .FirstOrDefaultAsync();

            return Json(new
            {
                doj = dojString,
                lastCreditDate = lastCreditDate?.ToString("yyyy-MM-dd")
            });
        }
        //[HttpGet]
        //public async Task<JsonResult> GetSettlementDates(int empCode)
        //{
        //    if (empCode <= 0)
        //        return Json(null);

        //    DateOnly? doj = await _db.Employees
        //        .Where(e => e.Id == empCode)
        //        .Select(e => e.EmploymentDetails.DateOfJoining)
        //        .FirstOrDefaultAsync();

        //    if (doj == null)
        //        return Json(null);
        //    string dojString = doj?.ToString("yyyy-MM-dd") ?? string.Empty;

        //    var vacationLeaveId = await _db.LookupDetails
        //        .Where(l => l.DetailName == "Vacation Leave")
        //        .Select(l => l.Id)
        //        .FirstOrDefaultAsync();

        //    var lastCreditDate = await _db.LeaveBalanceDetails
        //        .Where(l => l.EmployeeId == empCode && l.LeaveDetailId == vacationLeaveId)
        //        .Select(l => l.LastCreditDate)
        //        .FirstOrDefaultAsync();

        //    return Json(new
        //    {
        //        doj = dojString,
        //        lastCreditDate = lastCreditDate?.ToString("yyyy-MM-dd")
        //    });
        //}



    }
}
