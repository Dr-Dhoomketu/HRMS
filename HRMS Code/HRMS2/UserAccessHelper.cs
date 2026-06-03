using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Helpers
{
    public class UserAccessHelper
    {
        private readonly HRMSDbContext _context;
        private readonly IHttpContextAccessor _http;

        public UserAccessHelper(HRMSDbContext context, IHttpContextAccessor http)
        {
            _context = context;
            _http = http;
        }

        private async Task<User> GetCurrentUserAsync()
        {
            var username = _http.HttpContext.User.Identity?.Name;
            if (string.IsNullOrEmpty(username)) return null;

            return await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
        }

        // ---------------------------------------------------------
        // COMPANY ACCESS
        // ---------------------------------------------------------
        public async Task<List<int>> GetAccessibleCompaniesAsync()
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return new List<int>();

            // ADMIN → All companies
            if (user.RoleName == "Admin" || user.RoleName == "Super Admin")
            {
                return await _context.CompanyMasters
                    .Where(c => c.IsActive)
                    .Select(c => c.CompanyId)
                    .ToListAsync();
            }

            // For all other roles → return user company only
            var loc = await _context.LocationMasters
                .FirstOrDefaultAsync(l => l.LocationId == user.Locationid);

            if (loc == null) return new List<int>();

            return new List<int> { loc.Ref_CompanyId ?? 0 };
        }

        //public async Task<List<int>> GetAccessibleCompaniesAsync()
        //{
        //    var user = await GetCurrentUserAsync();
        //    if (user == null) return new List<int>();

        //    if (user.RoleName == "Admin" || user.RoleName == "Super Admin")
        //    {
        //        return await _context.CompanyMasters
        //            .Where(c => c.IsActive)
        //            .Select(c => c.CompanyId)
        //            .ToListAsync();
        //    }

        //    var loc = await _context.LocationMasters
        //        .FirstOrDefaultAsync(l => l.LocationId == user.Locationid);

        //    if (loc == null) return new List<int>();

        //    return new List<int> { loc.Ref_CompanyId ?? 0 };
        //}

        // ---------------------------------------------------------
        // LOCATION ACCESS
        // ---------------------------------------------------------
        public async Task<List<int>> GetAccessibleLocationsAsync(int? selectedCompanyId = null)
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return new List<int>();

            bool isAdmin = user.RoleName == "Admin" || user.RoleName == "Super Admin";
            bool isEmployee = user.RoleName == "Employee";

            // ---------------------------------------------
            // ADMIN → FULL ACCESS
            // ---------------------------------------------
            if (isAdmin)
            {
                if (selectedCompanyId == null || selectedCompanyId == 0)
                {
                    return await _context.LocationMasters
                        .Where(l => l.IsActive)
                        .Select(l => l.LocationId)
                        .ToListAsync();
                }

                return await _context.LocationMasters
                    .Where(l => l.IsActive && l.Ref_CompanyId == selectedCompanyId)
                    .Select(l => l.LocationId)
                    .ToListAsync();
            }

            // Fetch user location
            var userLoc = await _context.LocationMasters
                .FirstOrDefaultAsync(l => l.LocationId == user.Locationid);

            if (userLoc == null) return new List<int>();

            // ---------------------------------------------
            // EMPLOYEE → ONLY THEIR OWN LOCATION
            // (ignore global rule completely)
            // ---------------------------------------------
            if (isEmployee)
            {
                return new List<int> { userLoc.LocationId };
            }

            // ---------------------------------------------
            // HR / MANAGER / TL → GLOBAL RULE APPLIES
            // ---------------------------------------------
            int companyId = userLoc.Ref_CompanyId ?? 0;

            if (userLoc.IsGlobal)
            {
                int finalCompany = selectedCompanyId ?? companyId;

                return await _context.LocationMasters
                    .Where(l => l.IsActive && l.Ref_CompanyId == finalCompany)
                    .Select(l => l.LocationId)
                    .ToListAsync();
            }

            // ---------------------------------------------
            // NON-GLOBAL HR/MANAGER → only own location
            // ---------------------------------------------
            return new List<int> { userLoc.LocationId };
        }

    
    }
}
