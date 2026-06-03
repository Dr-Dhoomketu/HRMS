using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;


namespace HRMS2.Controllers.API
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class ValuesController : ControllerBase
    {
        private readonly IDropdownService _dropdownService;
        public ValuesController(IDropdownService dropdownService)
        {
            _dropdownService = dropdownService;
        }
        #region Company
        [HttpGet]
        public async Task<List<SelectListItem>> GetCompanySelectList()
        {
            return await _dropdownService.GetCompanySelectList();
        }
        #endregion
        #region Location
        [HttpGet]
        public async Task<List<SelectListItem>> GetLocationSelectList(int? companyId)
        {
            return await _dropdownService.GetLocationSelectList(companyId);
        }
        #endregion
        #region Lookup
        [HttpGet]
        public async Task<List<SelectListItem>> GetLookupSelectList(string lookupCode)
        {
            return await _dropdownService.GetLookupSelectList(lookupCode);
        }
        #endregion
        #region Category
        [HttpGet]
        public async Task<List<SelectListItem>> GetCategorySelectList(int? locationId, string? categoryType)
        {
            return await _dropdownService.GetCategorySelectList(locationId, categoryType);
        }
        #endregion
        #region Skills
        [HttpGet]
        public async Task<List<SelectListItem>> GetSkillIdSelectList()
        {
            return await (_dropdownService.GetSkillIdSelectList());
        }
        #endregion
        #region State-City
        [HttpGet]
        public async Task<List<SelectListItem>> GetStateSelectList(string? country)
        {
            return await (_dropdownService.GetStateSelectList(country));
        }
        [HttpGet]
        public async Task<List<SelectListItem>> GetCitySelectList(string? state)
        {
            return await (_dropdownService.GetCitySelectList(state));
        }
        #endregion
    }
}
