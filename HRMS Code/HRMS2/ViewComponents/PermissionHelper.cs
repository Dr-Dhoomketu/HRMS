using HRMS2.Data;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.ViewComponents
{
    public class PermissionHelper
    {
        private readonly HRMSDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PermissionHelper(HRMSDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<int>> GetPermissionsAsync(Guid pageId)
        {
            var roleId = Convert.ToInt32(_httpContextAccessor.HttpContext.User.FindFirst("RoleId")?.Value);

            var permissions = await _context.RolePagePermissions
                .Where(rpp => rpp.RoleID == roleId && rpp.PageID == pageId)
                .Select(rpp => (int)rpp.PermissionID) // force cast
                .ToListAsync();

            return permissions;
        }

        public async Task<bool> HasPermissionAsync(Guid pageId, int permissionId)
        {
            var roleId = Convert.ToInt32(_httpContextAccessor.HttpContext.User.FindFirst("RoleId")?.Value);

            return await _context.RolePagePermissions
                .AnyAsync(rpp => rpp.RoleID == roleId && rpp.PageID == pageId && rpp.PermissionID == permissionId);
        }
    }
}
