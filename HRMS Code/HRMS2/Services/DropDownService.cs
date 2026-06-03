using System.Security.Claims;
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace HRMS2.Services
{
    public class DropDownService : IDropdownService
    {
        private readonly HRMSDbContext _db;
        private readonly IMemoryCache _cache;
        private readonly IHttpContextAccessor _http;
        public DropDownService(HRMSDbContext db, UserAccessHelper userAccessHelper, IMemoryCache cache, IHttpContextAccessor http)
        {
            _db = db;
            _cache = cache;
            _http = http;
        }
        #region User Access
        public async Task<List<int>> GetAccessibleCompanyIdsAsync(int userId)
        {
            var user = _db.Users.Include(u => u.Role).FirstOrDefault(u => u.UserID == userId);
            List<int> temp = new();
            if (user == null)
                return temp;

            var roleName = user.Role?.RoleName;
            if (roleName == "Admin" || roleName == "Super Admin")
            {
                temp = await _db.CompanyMasters.Where(c => c.IsActive).Select(x => x.CompanyId).ToListAsync();
                return temp;
            }
            else if (roleName == "HR")
            {
                var isGlobal = _db.LocationMasters.Where(l => l.LocationId == user.Locationid).Select(x => x.IsGlobal).FirstOrDefault();
                if (isGlobal)
                {
                    temp = await _db.CompanyMasters.Where(c => c.IsActive).Select(x => x.CompanyId).ToListAsync();
                    return temp;
                }
            }
            temp = await _db.CompanyMasters.Where(c => c.IsActive && c.CompanyId == user.CompanyId).Select(x => x.CompanyId).ToListAsync();
            return temp;
        }

        public async Task<List<int>> GetAccessibleLocationIdsAsync(int userId)
        {
            var user = _db.Users.Include(u => u.Role).FirstOrDefault(u => u.UserID == userId);
            List<int> temp = new();
            if (user == null)
                return temp;

            var roleName = user.Role?.RoleName;
            if (roleName == "Admin" || roleName == "Super Admin")
            {
                temp = await _db.LocationMasters.Where(c => c.IsActive).Select(x => x.LocationId).ToListAsync();
                return temp;
            }
            else if (roleName == "HR")
            {
                var isGlobal = _db.LocationMasters.Where(l => l.LocationId == user.Locationid).Select(x => x.IsGlobal).FirstOrDefault();
                if (isGlobal)
                {
                    temp = await _db.LocationMasters.Where(c => c.IsActive).Select(x => x.LocationId).ToListAsync();
                    return temp;
                }
            }
            temp = await _db.LocationMasters.Where(c => c.IsActive && c.LocationId == user.Locationid).Select(x => x.LocationId).ToListAsync();
            return temp;
        }

        #endregion
        #region Companies
        public async Task<List<SelectListItem>> GetCompanySelectList()
        {
            string cacheKey = "Company_SelectList";
            int userId = int.Parse(_http?.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier).Value ?? "0");
            if (!_cache.TryGetValue(cacheKey, out List<SelectListItem> companies))
            {
                var allowedCompanies = await GetAccessibleCompanyIdsAsync(userId);

                companies = await _db.CompanyMasters
                    .Where(c => allowedCompanies.Contains(c.CompanyId) && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName
                    }).OrderBy(x => x.Text).ToListAsync();

                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))   // hard expiry
                    .SetSlidingExpiration(TimeSpan.FromMinutes(2));    // refresh if used

                _cache.Set(cacheKey, companies, cacheOptions);
            }

            return companies;
        }
        #endregion
        #region Locations
        public async Task<List<SelectListItem>> GetLocationSelectList(int? companyId)
        {
            string cacheKey = $"Location_SelectList_{companyId}";
            if (_cache.TryGetValue(cacheKey, out List<SelectListItem> locations))
                return locations;
            int userId = int.Parse(_http?.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier).Value ?? "0");
            var allowedLocations = await GetAccessibleLocationIdsAsync(userId);
            IQueryable<LocationMaster> query = _db.LocationMasters.Where(l => allowedLocations.Contains(l.LocationId) && l.IsActive);

            if (companyId.HasValue)
                query = query.Where(x => x.Ref_CompanyId == companyId.Value);

            locations = await query
                .Select(x => new SelectListItem
                {
                    Value = x.LocationId.ToString(),
                    Text = x.LocationName
                }).OrderBy(x => x.Text)
                .ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, locations, cacheOptions);

            return locations;
        }
        #endregion
        #region Lookups
        public async Task<List<String>> GetLookupNameList(string lookupCode)
        {
            string cacheKey = $"Lookup_NameList_{lookupCode}";
            if (!_cache.TryGetValue(cacheKey, out List<String> lookups))
            {
                var temp_lookup_code = await _db.Lookups.FirstOrDefaultAsync(l => l.LookupCode == lookupCode && l.Status);
                if (temp_lookup_code == null)
                    return new List<string>();
                IQueryable<LookupDetail> query = _db.LookupDetails.Where(ld => ld.RefLookupId == temp_lookup_code.id && ld.Status);
                if (!string.IsNullOrEmpty(temp_lookup_code.SortOrder) && temp_lookup_code.SortOrder == "DESC")
                    query = query.OrderByDescending(ld => ld.DetailName);
                else
                    query = query.OrderBy(ld => ld.DetailName);
                lookups = await query.AsNoTracking().Select(ld => ld.DetailName).ToListAsync();
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))   // hard expiry
                    .SetSlidingExpiration(TimeSpan.FromMinutes(2));    // refresh if used

                _cache.Set(cacheKey, lookups, cacheOptions);
            }
            return lookups;
        }
        public async Task<List<SelectListItem>> GetLookupSelectList(string lookupCode)
        {
            string cacheKey = $"Lookup_SelectList_{lookupCode}";
            if (!_cache.TryGetValue(cacheKey, out List<SelectListItem> lookups))
            {
                var temp_lookup_code = await _db.Lookups.FirstOrDefaultAsync(l => l.LookupCode == lookupCode && l.Status);
                if (temp_lookup_code == null)
                    return new List<SelectListItem>();
                IQueryable<LookupDetail> query = _db.LookupDetails.Where(ld => ld.RefLookupId == temp_lookup_code.id && ld.Status);
                if (!string.IsNullOrEmpty(temp_lookup_code.SortOrder) && temp_lookup_code.SortOrder == "DESC")
                    query = query.OrderByDescending(ld => ld.DetailName);
                else
                    query = query.OrderBy(ld => ld.DetailName);
                lookups = await query.AsNoTracking().Select(ld => new SelectListItem(ld.DetailName, ld.DetailName))
                        .ToListAsync();
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))   // hard expiry
                    .SetSlidingExpiration(TimeSpan.FromMinutes(2));    // refresh if used

                _cache.Set(cacheKey, lookups, cacheOptions);
            }
            return lookups;
        }

        public async Task<List<SelectListItem>> GetLookupSelectListId(string lookupCode)
        {
            string cacheKey = $"Lookup_SelectListId_{lookupCode}";
            if (!_cache.TryGetValue(cacheKey, out List<SelectListItem> lookups))
            {
                var temp_lookup_code = await _db.Lookups.FirstOrDefaultAsync(l => l.LookupCode == lookupCode && l.Status);
                if (temp_lookup_code == null)
                    return new List<SelectListItem>();
                IQueryable<LookupDetail> query = _db.LookupDetails.Where(ld => ld.RefLookupId == temp_lookup_code.id && ld.Status);
                if (!string.IsNullOrEmpty(temp_lookup_code.SortOrder) && temp_lookup_code.SortOrder == "DESC")
                    query = query.OrderByDescending(ld => ld.DetailName);
                else
                    query = query.OrderBy(ld => ld.DetailName);
                lookups = await query.AsNoTracking().Select(ld => new SelectListItem(ld.DetailName, ld.Id.ToString()))
                        .ToListAsync();
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))   // hard expiry
                    .SetSlidingExpiration(TimeSpan.FromMinutes(2));    // refresh if used

                _cache.Set(cacheKey, lookups, cacheOptions);
            }
            return lookups;
        }
        #endregion
        #region Categories
        public async Task<List<String>> GetCategoryNameList(int? locationId, string? categoryType)
        {
            string cacheKey = $"Category_NameList_{locationId}_{categoryType}";

            if (_cache.TryGetValue(cacheKey, out List<String> categories))
                return categories;

            IQueryable<CategoryMaster> query = _db.CategoryMasters.Where(x => x.IsActive);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            if (!string.IsNullOrWhiteSpace(categoryType))
                query = query.Where(x => x.CategoryType == categoryType);

            categories = await query.AsNoTracking().Select(x => x.CategoryName).OrderBy(x => x).ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, categories, cacheOptions);

            return categories;
        }
        public async Task<List<SelectListItem>> GetCategorySelectList(int? locationId, string? categoryType)
        {
            string cacheKey = $"Category_SelectList_{locationId}_{categoryType}";

            if (_cache.TryGetValue(cacheKey, out List<SelectListItem> categories))
                return categories;

            IQueryable<CategoryMaster> query = _db.CategoryMasters.Where(x => x.IsActive);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            if (!string.IsNullOrWhiteSpace(categoryType))
                query = query.Where(x => x.CategoryType == categoryType);

            categories = await query.AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.CategoryId.ToString(),
                    Text = x.CategoryName
                }).OrderBy(x => x.Text)
                .ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, categories, cacheOptions);

            return categories;
        }

        #endregion
        #region Departments
        public async Task<List<String>> GetDepartmentNameList(int? locationId)
        {
            string cacheKey = $"Department_NameList_{locationId}";
            if (_cache.TryGetValue(cacheKey, out List<String> departments))
                return departments;

            IQueryable<DepartmentMaster> query = _db.DepartmentMasters.Where(d => d.IsActive).OrderBy(x => x.DepartmentName);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            departments = await query.AsNoTracking().Select(x => x.DepartmentName).ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, departments, cacheOptions);

            return departments;
        }
        public async Task<List<SelectListItem>> GetDepartmentSelectList(int? locationId)
        {
            string cacheKey = $"Department_SelectList_{locationId}";
            if (_cache.TryGetValue(cacheKey, out List<SelectListItem> departments))
                return departments;

            IQueryable<DepartmentMaster> query = _db.DepartmentMasters.Where(d => d.IsActive);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            departments = await query.AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.DepartmentId.ToString(),
                    Text = x.DepartmentName
                }).OrderBy(x => x.Text)
                .ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, departments, cacheOptions);

            return departments;
        }
        #endregion
        #region Designations
        public async Task<List<String>> GetDesignationNameList(int? locationId, int? level, bool order = true)
        {
            string cacheKey = $"Designation_NameList_{locationId}_{level}_{order}";
            if (_cache.TryGetValue(cacheKey, out List<String> designations))
                return designations;

            IQueryable<DesignationMaster> query = _db.DesignationMasters.Where(d => d.IsActive).OrderBy(x => x.DesignationName);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            if (level.HasValue && order)
                query = query.Where(x => x.Level < level);

            else if (level.HasValue && !order)
                query = query.Where(x => x.Level >= level);

            designations = await query.AsNoTracking().Select(x => x.DesignationName).ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, designations, cacheOptions);

            return designations;
        }
        public async Task<List<SelectListItem>> GetDesignationSelectList(int? locationId, int? level, bool order = true)//order - true -> more than level, false -> less than level
        {
            string cacheKey = $"Designation_SelectList_{locationId}_{level}_{order}";
            if (_cache.TryGetValue(cacheKey, out List<SelectListItem> designations))
                return designations;

            IQueryable<DesignationMaster> query = _db.DesignationMasters.Where(d => d.IsActive);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            if (level.HasValue && order)
                query = query.Where(x => x.Level < level);

            else if (level.HasValue && !order)
                query = query.Where(x => x.Level >= level);

            designations = await query.AsNoTracking()
                    .Select(x => new SelectListItem
                    {
                        Value = x.DesigId.ToString(),
                        Text = x.DesignationName
                    }).OrderBy(x => x.Text)
                    .ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, designations, cacheOptions);

            return designations;
        }
        #endregion
        #region Skills
        public async Task<List<SelectListItem>> GetSkillIdSelectList()
        {
            List<SelectListItem> skills = await _db.SkillMasters.AsNoTracking()
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToListAsync();
            return skills;
        }

        public async Task<List<SelectListItem>> GetSkillNameSelectList()
        {
            List<SelectListItem> skills = await _db.SkillMasters.AsNoTracking()
                .Select(s => new SelectListItem
                {
                    Value = s.Name,
                    Text = s.Name
                })
                .ToListAsync();
            return skills;
        }
        #endregion
        #region Grade
        public async Task<List<string>> GetGradeNameList(int? locationId)
        {
            string cacheKey = $"Grade_NameList_{locationId}";
            if (_cache.TryGetValue(cacheKey, out List<String> grades))
                return grades;

            IQueryable<GradeMaster> query = _db.GradeMasters.Where(d => d.IsActive).OrderBy(x => x.GradeName);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            grades = await query.AsNoTracking().Select(x => x.GradeName).ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, grades, cacheOptions);

            return grades;
        }

        public async Task<List<SelectListItem>> GetGradeSelectList(int? locationId)
        {
            string cacheKey = $"Grade_SelectList_{locationId}";
            if (_cache.TryGetValue(cacheKey, out List<SelectListItem> grades))
                return grades;

            IQueryable<GradeMaster> query = _db.GradeMasters.Where(d => d.IsActive);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            grades = await query.AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.GradeId.ToString(),
                    Text = x.GradeName
                }).OrderBy(x => x.Text)
                .ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, grades, cacheOptions);

            return grades;
        }

        #endregion
        #region Country-State-City-Nationality
        public async Task<List<SelectListItem>> GetCountrySelectList()
        {

            List<SelectListItem> countries = await _db.Countries.AsNoTracking().Select(x => new SelectListItem
            {
                Value = x.Name.ToString(),
                Text = x.Name.ToString()
            }).OrderBy(x => x.Text).ToListAsync();
            return countries;
        }
        public async Task<List<String>> GetCountryNameList()
        {
            List<String> countries = await _db.Countries.AsNoTracking().Select(x => x.Name).OrderBy(x => x).ToListAsync();
            return countries;
        }

        public async Task<List<SelectListItem>> GetStateSelectList(string? country)
        {
            IQueryable<State> query = _db.States.Include(x => x.Country);

            if (!String.IsNullOrEmpty(country))
                query = query.Where(x => x.Country.Name.Equals(country));

            List<SelectListItem> states = await query.AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.Name.ToString(),
                    Text = x.Name
                }).OrderBy(x => x.Text)
                .ToListAsync();

            return states;
        }
        public async Task<List<String>> GetStateNameList(string? country)
        {
            IQueryable<State> query = _db.States.Include(x => x.Country);

            if (!String.IsNullOrEmpty(country))
                query = query.Where(x => x.Country.Name.Equals(country));

            List<String> states = await query.AsNoTracking().Select(x => x.Name).OrderBy(x => x).ToListAsync();

            return states;
        }

        public async Task<List<SelectListItem>> GetCitySelectList(string? state)
        {
            IQueryable<City> query = _db.Cities.Include(x => x.State);

            if (!String.IsNullOrEmpty(state))
                query = query.Where(x => x.State.Name.Equals(state));

            List<SelectListItem> cities = await query.AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.Name.ToString(),
                    Text = x.Name
                }).OrderBy(x => x.Text)
                .ToListAsync();

            return cities;
        }
        public async Task<List<String>> GetCityNameList(string? state)
        {
            IQueryable<City> query = _db.Cities.Include(x => x.State);

            if (!String.IsNullOrEmpty(state))
                query = query.Where(x => x.State.Name.Equals(state));

            List<String> cities = await query.AsNoTracking().Select(x => x.Name).OrderBy(x => x).ToListAsync();

            return cities;
        }

        public async Task<List<SelectListItem>> GetNationalitySelectList()
        {
            List<SelectListItem> nationalities = await _db.Countries.AsNoTracking().Select(x => new SelectListItem
            {
                Value = x.Nationality.ToString(),
                Text = x.Nationality.ToString()
            }).OrderBy(x => x.Text).ToListAsync();

            return nationalities;
        }

        public async Task<List<String>> GetNationalityNameList()
        {

            List<String> nationalities = await _db.Countries.AsNoTracking().Select(x => x.Nationality).OrderBy(x => x).ToListAsync();

            return nationalities;
        }

        public async Task<List<SelectListItem>> GetCountryCodeSelectList()
        {
            List<SelectListItem> countryCodes = await _db.Countries.AsNoTracking().OrderBy(x => x.CountryCode).Select(x => new SelectListItem
            {
                Value = "+" + x.PhoneCode.ToString(),
                Text = $"{x.Name}(+{x.PhoneCode})"
            }).ToListAsync();

            return countryCodes;
        }
        #endregion
        #region Shift
        public async Task<List<SelectListItem>> GetShiftSelectList(int? locationId)
        {
            string cacheKey = $"Shift_SelectList_{locationId}";
            if (_cache.TryGetValue(cacheKey, out List<SelectListItem> shifts))
                return shifts;

            IQueryable<ShiftMaster> query = _db.ShiftMasters.Where(d => d.IsActive);

            if (locationId.HasValue)
                query = query.Where(x => x.Ref_LocationId == locationId.Value);

            shifts = await query.AsNoTracking()
                .OrderBy(x => x.ShiftCode)
                .Select(x => new SelectListItem
                {
                    Value = x.ShiftId.ToString(),
                    Text = x.StartTime.ToString(@"hh\:mm") + "-" + x.EndTime.ToString(@"hh\:mm"),
                })
                .ToListAsync();

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(10))
                .SetSlidingExpiration(TimeSpan.FromMinutes(2));

            _cache.Set(cacheKey, shifts, cacheOptions);

            return shifts;
        }
        #endregion
    }
}
