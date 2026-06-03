using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRMS2.Services
{
    public interface IDropdownService
    {
        //User Access
        public Task<List<int>> GetAccessibleCompanyIdsAsync(int userId);
        public Task<List<int>> GetAccessibleLocationIdsAsync(int userId);

        //Company
        public Task<List<SelectListItem>> GetCompanySelectList();

        //Location
        public Task<List<SelectListItem>> GetLocationSelectList(int? companyId);

        //Lookup
        public Task<List<String>> GetLookupNameList(string lookupCode);
        public Task<List<SelectListItem>> GetLookupSelectList(string lookupCode);
        public Task<List<SelectListItem>> GetLookupSelectListId(string lookupCode);

        //Category
        public Task<List<String>> GetCategoryNameList(int? locationId, string? categoryType);
        public Task<List<SelectListItem>> GetCategorySelectList(int? locationId, string? categoryType);

        //Department
        public Task<List<String>> GetDepartmentNameList(int? locationId);
        public Task<List<SelectListItem>> GetDepartmentSelectList(int? locationId);

        //Designation
        public Task<List<String>> GetDesignationNameList(int? locationId, int? level, bool order = true);
        public Task<List<SelectListItem>> GetDesignationSelectList(int? locationId, int? level, bool order = true);//order - true -> more than level, false -> less than level 

        //Skill
        public Task<List<SelectListItem>> GetSkillIdSelectList();
        public Task<List<SelectListItem>> GetSkillNameSelectList();

        //Grade
        public Task<List<String>> GetGradeNameList(int? locationId);
        public Task<List<SelectListItem>> GetGradeSelectList(int? locationId);

        //Country-State-City-Nationality
        public Task<List<SelectListItem>> GetCountrySelectList();
        public Task<List<String>> GetCountryNameList();
        public Task<List<SelectListItem>> GetStateSelectList(string? country);
        public Task<List<String>> GetStateNameList(string? country);
        public Task<List<SelectListItem>> GetCitySelectList(string? state);
        public Task<List<String>> GetCityNameList(string? state);
        public Task<List<SelectListItem>> GetNationalitySelectList();
        public Task<List<String>> GetNationalityNameList();
        public Task<List<SelectListItem>> GetCountryCodeSelectList();

        //Shift
        public Task<List<SelectListItem>> GetShiftSelectList(int? locationId);
    }
}
