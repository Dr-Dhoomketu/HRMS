using System.Security.Claims;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Models.ClassModels;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public abstract class BasePageController : Controller
    {
        protected readonly PermissionHelper _permissionHelper;
        protected readonly HRMSDbContext _context;
        protected User? CurrentUserDetails;

        protected BasePageController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }

        #region Current user / employee helpers

        //protected bool IsAdminUser()
        //{
        //    var roleIdClaim = User.FindFirst("RoleId");
        //    var roleId = roleIdClaim != null ? Convert.ToInt32(roleIdClaim.Value) : -1;
        //    return roleId == 9; // for AdminUser roles.RoleId = 9 (admin)
        //}
        protected bool IsAdminUser()
        {
            var roleName = User.FindFirst(ClaimTypes.Role)?.Value;

            return string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(roleName, "Super Admin", StringComparison.OrdinalIgnoreCase);
        }

        //protected bool IsAdminUser()
        //{
        //    var roleName = User.FindFirst(ClaimTypes.Role)?.Value;
        //    return string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase);
        //}

        protected int GetCurrentUserId()
		{
			var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
			return userIdClaim != null ? Convert.ToInt32(userIdClaim.Value) : 0;
		}
        protected int GetCurrentUserIdFromSession()
        {
            return HttpContext.Session.GetInt32("UserID") ?? 0;
        }

        protected async Task<User?> GetCurrentUserDetailsAsync()
        {
            if (CurrentUserDetails == null)
            {
                //var userId = GetCurrentUserId();
                var userId = GetCurrentUserIdFromSession();
                if (userId <= 0) return null;

                CurrentUserDetails = await GetUserDetailsByUserIdAsync(userId);
            }
            return CurrentUserDetails;
        }


		protected async Task<CurrentEmployeeDetails> GetEmployeeForCurrentUserAsync()
		{
			//var userId = GetCurrentUserId();
			var userId = GetCurrentUserIdFromSession();
			if (userId <= 0)
				return new CurrentEmployeeDetails();

			User? userDetails = await GetUserDetailsByUserIdAsync(userId);
			if (userDetails == null || string.IsNullOrWhiteSpace(userDetails.Username))
				return new CurrentEmployeeDetails();

			var result = new CurrentEmployeeDetails();
			result.IsAdminUser = IsAdminUser();
			result.Employee = await _context.Employees
				.AsNoTracking()
				.FirstOrDefaultAsync(e => e.EmployeeCode == userDetails.Username);

			return result;
		}


		protected async Task<List<Employee>> GetReportingEmployeesToCurrentUserAsync()
        {
            var ud = await GetCurrentUserDetailsAsync();
            if (ud == null || string.IsNullOrWhiteSpace(ud.Username))
                return new List<Employee>();

            string supervisorCode = ud.Username;
            var employees = await _context.Employees
                .AsNoTracking()
                .Where(e => e.EmploymentDetails.ReportingManager.EmployeeCode == supervisorCode)
                .ToListAsync();

            return employees;
        }

        protected async Task<IQueryable<Employee>> GetReportingEmployeesToCurrentUserQueryAsync(bool isAdminUser = false)
        {
            var ud = await GetCurrentUserDetailsAsync();

            if (ud == null || string.IsNullOrWhiteSpace(ud.Username))
            {
                return _context.Employees
                    .AsNoTracking()
                    .Where(e => false);
            }

            string supervisorCode = ud.Username; //supervisorCode in employee is related to the users.Username
            var query = _context.Employees
                .AsNoTracking();

            // if user is not admin : mean to applyfilter on supervisor field
            if (!isAdminUser)
            {
                query = query.Where(e => e.EmploymentDetails.ReportingManager.EmployeeCode == supervisorCode);
            }

            return query;
        }


        protected virtual async Task<User?> GetUserDetailsByUserIdAsync(int userId)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);
        }


        #endregion

        #region Permissions
        protected async Task<Guid> SetupPagePermissionsAsync(string pageName)
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == pageName)
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return Guid.Empty;
            }

            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);       // Add
            var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);    // Delete
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);      // Edit
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);      // View
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);  // No Access
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);// Full Access

            if (canNoAccess)
            {
                ViewBag.HasNoAccess = true;
                return pageId;
            }

            if (canFullAccess)
            {
                canView = canAdd = canEdit = canDelete = true;
            }

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;

            return pageId;
        }

        #endregion

        #region Lookup helpers

        /// <summary>
        /// Common lookup helper usable by all derived controllers.
        /// </summary>
        protected List<SelectListItem> GetLookupOptionsByCode(string lookupCode)
        {
            var lookup = _context.Lookups
                .FirstOrDefault(l => l.LookupCode == lookupCode && l.Status == true);

            if (lookup == null)
            {
                return new List<SelectListItem>();
            }

            var query = _context.LookupDetails
                .Where(ld => ld.RefLookupId == lookup.id && ld.Status == true);

            // Apply sorting
            if (!string.IsNullOrEmpty(lookup.SortOrder) &&
                lookup.SortOrder.Equals("DESC", StringComparison.OrdinalIgnoreCase))
            {
                query = query.OrderByDescending(ld => ld.DetailName);
            }
            else
            {
                query = query.OrderBy(ld => ld.DetailName);
            }

            return query
                .Select(ld => new SelectListItem
                {
                    Value = ld.Id.ToString(),
                    Text = ld.DetailName
                })
                .ToList();
        }

        #endregion
    }
}
