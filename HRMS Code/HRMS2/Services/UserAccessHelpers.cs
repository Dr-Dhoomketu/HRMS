using HRMS2.Models;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace HRMS2.Helpers
{
    public class UserAccessHelpers
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserAccessHelpers(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public LoggedInUserVM GetLoggedInUser()
        {
            var user = _httpContextAccessor.HttpContext?.User;

            return new LoggedInUserVM
            {
                UserId = int.Parse(user?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0"),
                UserName = user?.FindFirst(ClaimTypes.Name)?.Value ?? "",   //  REQUIRED
                RoleId = int.Parse(user?.FindFirst("RoleId")?.Value ?? "0"),
                CompanyId = int.Parse(user?.FindFirst("CompanyId")?.Value ?? "0"),
                LocationId = string.IsNullOrEmpty(user?.FindFirst("LocationId")?.Value)
                    ? null
                    : int.Parse(user.FindFirst("LocationId")!.Value)
            };
        }

    
}
}
