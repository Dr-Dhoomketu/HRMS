//using HRMS2.Data;
//using HRMS2.ViewModels;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using System.Linq;

//namespace HRMS2.Helpers
//{
//    public static class AccessRuleEngine
//    {
//        public static void ApplyAccessRules(
//            UserAccessModel access,
//            DesignationViewModel model,
//            HRMSDbContext db)
//        {
//            // Admins have full access
//            if (access.IsSuperAdmin || access.IsAdmin)
//            {
//                model.Companies = db.CompanyMasters
//                    .Where(c => c.IsActive)
//                    .Select(c => new SelectListItem
//                    {
//                        Value = c.CompanyId.ToString(),
//                        Text = c.CompanyName
//                    }).ToList();

//                model.Locations = db.LocationMasters
//                    .Where(l => l.IsActive)
//                    .Select(l => new SelectListItem
//                    {
//                        Value = l.LocationId.ToString(),
//                        Text = l.LocationName
//                    }).ToList();

//                return;
//            }

//            // Other roles → company always fixed
//            model.Companies = db.CompanyMasters
//                .Where(c => c.CompanyId == access.UserCompanyId)
//                .Select(c => new SelectListItem
//                {
//                    Value = c.CompanyId.ToString(),
//                    Text = c.CompanyName
//                }).ToList();

//            model.CompanyId = access.UserCompanyId;

//            // Location rules
//            if (access.UserLocationIsGlobal)
//            {
//                // Global location → can see all locations in the company
//                model.Locations = db.LocationMasters
//                    .Where(l => l.Ref_CompanyId == access.UserCompanyId && l.IsActive)
//                    .Select(l => new SelectListItem
//                    {
//                        Value = l.LocationId.ToString(),
//                        Text = l.LocationName
//                    }).ToList();
//            }
//            else
//            {
//                // Non-global → only own location
//                model.Locations = db.LocationMasters
//                    .Where(l => l.LocationId == access.UserLocationId && l.IsActive)
//                    .Select(l => new SelectListItem
//                    {
//                        Value = l.LocationId.ToString(),
//                        Text = l.LocationName
//                    }).ToList();

//                model.LocationId = access.UserLocationId;
//            }
//        }
//    }
//}
