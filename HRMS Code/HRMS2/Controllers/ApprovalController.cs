
using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Spreadsheet;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    public class ApprovalController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _db;
        private readonly IWebHostEnvironment _environment;
        public ApprovalController(HRMSDbContext context, IWebHostEnvironment environment, PermissionHelper permissionHelper)
        {
            _db = context;
            _environment = environment;
            _permissionHelper = permissionHelper;
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            try
            {
                var pageId = await _db.Pages
                    .Where(p => p.PageName == "Approval Configuration")
                    .Select(p => p.PageID)
                    .FirstOrDefaultAsync();

                if (pageId == Guid.Empty)
                    return NotFound("Page not found.");

                var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
                var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
                var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
                var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
                var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
                var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

                if (canNoAccess) return RedirectToAction("AccessDenied", "Login");
                if (canFullAccess) canAdd = canDelete = canEdit = canView = true;

                if (!canView)
                    return View(new List<ApprovalConfiguration>());



                var approvalData = await _db.ApprovalConfigurations
                    .Join(_db.CompanyMasters, ac => ac.CompanyId, comp => comp.CompanyId, (ac, comp) => new { ac, comp })
                    .Join(_db.CorporateMasters, t => t.ac.CorporateId, corp => corp.CorporateId, (t, corp) => new { t.ac, t.comp, corp })
                    .Join(_db.LocationMasters, t => t.ac.LocationId, loc => loc.LocationId, (t, loc) => new
                    {
                        t.ac,
                        t.comp.CompanyName,
                        t.corp.CorporateName,
                        loc.LocationName,
                        t.ac.IsActive,
                        t.ac.FromDate,
                        t.ac.ToDate
                    })
                    .ToListAsync();


                var categories = await _db.CategoryMasters.ToListAsync();
                var lookups = await _db.LookupDetails.ToListAsync();


                var combined = (from ac in approvalData
                                join lookup in lookups on ac.ac.ApprovalTypeId equals lookup.Id into lookupJoin
                                from lookup in lookupJoin.DefaultIfEmpty()

                                select new ApprovalConfiguration
                                {
                                    ConfigId = ac.ac.ConfigId,
                                    CompanyId = ac.ac.CompanyId,
                                    CorporateId = ac.ac.CorporateId,
                                    LocationId = ac.ac.LocationId,
                                    ApprovalTypeId = ac.ac.ApprovalTypeId,
                                    ApprovalTypeName = lookup?.DetailName ?? "N/A",

                                    // 🟢 Category T1 Only
                                    EmployeeCategoryT1 = categories.FirstOrDefault(c => c.CategoryId == ac.ac.EmployeeCategoryT1)?.CategoryId ?? ac.ac.EmployeeCategoryT1,


                                    // 🟢 Roles - Only T1
                                    ApproverT1Roles = ac.ac.ApproverT1Roles,

                                    CompanyName = ac.CompanyName,
                                    CorporateName = ac.CorporateName,
                                    LocationName = ac.LocationName,

                                    FromDate = ac.FromDate,
                                    ToDate = ac.ToDate,
                                    IsActive = ac.IsActive
                                })
                                .OrderByDescending(x => x.ConfigId)
                                .ToList();



                var roleIds = combined
                    .SelectMany(x =>
                        (x.ApproverT1Roles ?? "")
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(int.Parse))
                    .Distinct()
                    .ToList();

                var rolesDict = await _db.Roles
                    .Where(r => roleIds.Contains(r.RoleID))
                    .ToDictionaryAsync(r => r.RoleID, r => r.RoleName);

                foreach (var item in combined)
                {
                    item.ApproverT1Roles = string.Join(", ",
                        (item.ApproverT1Roles ?? "")
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(id => rolesDict.ContainsKey(int.Parse(id)) ? rolesDict[int.Parse(id)] : id));
                }

                ViewBag.CanAdd = canAdd;
                ViewBag.CanEdit = canEdit;
                ViewBag.CanDelete = canDelete;
                ViewBag.CanView = canView;

                return View(combined);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error loading list: " + ex.Message;
                return View(new List<ApprovalConfiguration>());
            }
        }




        public IActionResult Index()
        {

            ViewBag.ApprovalTypes = GetLookupOptionsByCode("LKP0019");

            ViewBag.Departments = _db.DepartmentMasters
                .Select(d => new SelectListItem
                {
                    Value = d.DepartmentId.ToString(),
                    Text = d.DepartmentName
                })
                .ToList();

            // Role List for Dynamic Binding
            var roles = _db.Roles
                .Select(r => new { r.RoleID, r.RoleCode, r.RoleName })
                .OrderBy(r => r.RoleName)
                .ToList();

            ViewBag.Roles = roles; // For checkboxes
            ViewBag.OverrideRoles = new SelectList(roles, "RoleID", "RoleName"); // For dropdowns
                                                                                 //  Company Dropdown
            ViewBag.CompanyList = _db.CompanyMasters
                .Where(c => c.IsActive)
                .OrderBy(c => c.CompanyName)
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName
                })
                .ToList();


            // Employee Category Dropdown (from CategoryMasters)
            ViewBag.CategoryList = _db.CategoryMasters
      .Where(c => c.IsActive)
      .OrderBy(c => c.CategoryName)
      .Select(c => new SelectListItem
      {
          Value = c.CategoryId.ToString(),
          Text = c.CategoryName
      })
      .ToList();

            return View();
        }
        [HttpGet]
        public async Task<IActionResult> GetEmployeeCategories(int companyId, int locationId)
        {
            var categories = await _db.CategoryMasters
                .Where(c =>
                    c.Ref_CompanyId == companyId &&
                    c.Ref_LocationId == locationId &&
                    c.CategoryType == "Employee" &&
                    c.IsActive == true
                )
                .OrderBy(c => c.CategoryName)
                .Select(c => new
                {
                    id = c.CategoryId,
                    name = c.CategoryName
                })
                .ToListAsync();

            return Ok(categories);
        }

        private List<SelectListItem> GetLookupOptionsByCode(string code)
        {
            var lookup = _db.Lookups.FirstOrDefault(l => l.LookupCode == code && l.Status);
            if (lookup == null) return new List<SelectListItem>();

            return _db.LookupDetails
                .Where(ld => ld.RefLookupId == lookup.id && ld.Status)
                .OrderBy(ld => ld.DetailName)
                .Select(ld => new SelectListItem
                {
                    Value = ld.Id.ToString(),   // This will be ApprovalTypeId
                    Text = ld.DetailName        // This will show the approval type name
                })
                .ToList();
        }

        [HttpGet]
        public JsonResult GetCorporatesByCompany(int companyId)
        {
            var company = _db.CompanyMasters
                .FirstOrDefault(c => c.CompanyId == companyId && c.IsActive);

            if (company == null)
                return Json(new List<object>());

            var corporates = _db.CorporateMasters
                .Where(c => c.CorporateId == company.Ref_CorporateId && c.IsActive)
                .Select(c => new
                {
                    corporateId = c.CorporateId,
                    corporateName = c.CorporateName
                })
                .ToList();

            return Json(corporates);
        }




        [HttpGet]
        public JsonResult GetLocationsByCompanyAndCorporate(int companyId, int corporateId)
        {
            var locations = _db.LocationMasters
                .Where(l => l.Ref_CompanyId == companyId && l.IsActive)
                .Select(l => new
                {
                    locationId = l.LocationId,
                    locationName = l.LocationName
                })
                .ToList();

            return Json(locations);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteConfirmed(int id)
        {
            try
            {
                var config = _db.ApprovalConfigurations.Find(id);
                if (config == null)
                    return Json(new { success = false, message = "Record not found." });

                _db.ApprovalConfigurations.Remove(config);
                _db.SaveChanges();

                return Json(new { success = true, message = "Deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ApprovalConfiguration model, string actionType)
        {
            try
            {
                if (model == null)
                {
                    TempData["Error"] = "Invalid form submission.";
                    return RedirectToAction("List");
                }
                int categoryId = _db.CategoryMasters
                          .Where(c => c.CategoryId == model.EmployeeCategoryT1)
                          .Select(c => c.CategoryId)
                          .FirstOrDefault();


                var existing = _db.ApprovalConfigurations
                    .FirstOrDefault(x =>
                        x.CompanyId == model.CompanyId &&
                        x.CorporateId == model.CorporateId &&
                        x.LocationId == model.LocationId &&
                        x.ApprovalTypeId == model.ApprovalTypeId &&
                        x.EmployeeCategoryT1 == categoryId &&
                        x.IsActive == true
                    );

                string t1Roles = model.ApproverT1Roles ?? "";
                string accessScope =
"Self";

                if (!string.IsNullOrEmpty(t1Roles))
                {
                    var firstRole =
                    t1Roles.Split(',')
                           .FirstOrDefault();

                    if (firstRole != null)
                    {
                        var p =
                        firstRole.Split(':');

                        accessScope =
                        p.Length > 2
                        ? p[2]
                        : "Self";
                    }
                }

                string t1RolesOnly = string.Join(",",
                    t1Roles.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(r => r.Split(':')[0].Trim()));

                string t1Json = "[" + string.Join(",",
                    t1Roles.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(r =>
                        {
                            var p = r.Split(':');
                            //return $"{{\"RoleID\":{p[0]},\"Level\":{(p.Length > 1 ? p[1] : "0")}}}";
                            return
                            $@"{{
""RoleID"":{p[0]},
""Level"":{p[1]},
""Access"":""{(p.Length > 2 ? p[2] : "Self")}""
}}";
                        })
                ) + "]";


                if (existing != null)
                {
                    existing.IsActive = false;
                    existing.ToDate = DateTime.Now;

                    _db.ApprovalConfigurations.Update(existing);

                    var newVersion = new ApprovalConfiguration
                    {
                        CompanyId = model.CompanyId,
                        CorporateId = model.CorporateId,
                        LocationId = model.LocationId,
                        ApprovalTypeId = model.ApprovalTypeId,

                        EmployeeCategoryT1 = categoryId,

                        ApproverT1Roles = t1RolesOnly,
                        ApproverT1Json = t1Json,
                        ApproverT1OverrideRoleId = model.ApproverT1OverrideRoleId,
                        AccessScope = accessScope,
                        IsActive = true,
                        FromDate = DateTime.Now,
                        ToDate = null,
                        CreatedDate = DateTime.Now
                    };

                    _db.ApprovalConfigurations.Add(newVersion);
                    _db.SaveChanges();

                    TempData["Success"] = "Updated successfully!";
                }
                else
                {
                    model.EmployeeCategoryT1 = categoryId;

                    model.ApproverT1Roles = t1RolesOnly;
                    model.ApproverT1Json = t1Json;
                    model.AccessScope = accessScope;
                    model.IsActive = true;
                    model.FromDate = DateTime.Now;

                    _db.ApprovalConfigurations.Add(model);
                    _db.SaveChanges();

                    TempData["Success"] = "New Approval Configuration Added!";
                }


                if (actionType == "SaveMore")
                {
                    // Stay on same page & clear form
                    return RedirectToAction("Index");   // <-- Your create page
                }
                else
                {
                    // Normal Save → go to list
                    return RedirectToAction("List");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error: " + ex.Message;
                return RedirectToAction("List");
            }
        }



    }
}




