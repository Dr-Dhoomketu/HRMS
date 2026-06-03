using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    public class CategoryController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _context;
        public CategoryController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }
        //public IActionResult Index()
        //{
        //    var categories = _context.CategoryMasters.OrderByDescending(x=>x.CategoryId).ToList();
        //    return View(categories);
        //}

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Category")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
            {
                return NotFound("Page not found in database.");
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

            var categories = canView
                ? await _context.CategoryMasters
                    .OrderByDescending(x => x.CategoryId)
                    .ToListAsync()
                : new List<CategoryMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(categories);
        }
        [HttpGet]
        public JsonResult GetLocationsByCompany(int companyId)
        {
            var locations = _context.LocationMasters
                                    .Where(l => l.Ref_CompanyId == companyId && l.IsActive == true)
                                    .Select(l => new { l.LocationId, l.LocationName })
                                    .ToList();

            return Json(locations);
        }

        [HttpGet]
        public IActionResult CreateCategory()
        {
            ViewBag.CategoryTypes = GetLookupOptionsByCode("LKP0021");
            var lastcode = _context.CategoryMasters.OrderByDescending(x => x.CategoryId)
                .Select(x => x.CategoryCode).FirstOrDefault();

            string newCode = "CAT0001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "CAT" + (num + 1).ToString("D4");
            }
            ViewBag.NewCategoryCode = newCode;

            ViewBag.Corporates = _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefault();

            if (ViewBag.Corporates != null)
            {
                int corporateid = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName
                    })
                    .ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }
            return View();
        }

        [HttpPost]
        public IActionResult Create(CategoryMaster category)
        {
            
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            int userId = userIdClaim != null ? Convert.ToInt32(userIdClaim.Value) : 0;
            ViewBag.CategoryTypes = GetLookupOptionsByCode("LKP0021");

            category.CategoryCode = category?.CategoryCode == null ? "" : category.CategoryCode;
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors)
                                              .Select(e => e.ErrorMessage)
                                              .ToList();

                Console.WriteLine(string.Join(", ", errors));
            }


            if (ModelState.IsValid)
            {
                int lookupDetailId = Convert.ToInt32(category.CategoryType);

                // Get full lookup record
                var lookupDetail = _context.LookupDetails
                    .FirstOrDefault(x => x.Id == lookupDetailId);

                if (lookupDetail != null)
                {
                    // Save separate columns
                    category.CategoryTypeValue = lookupDetail.Id;              
                    category.CategoryType = lookupDetail.DetailName;          
                }

                category.CreatedDate = DateTime.Now;
                category.CreatedBy = userId;

                _context.CategoryMasters.Add(category);
                _context.SaveChanges();

                //string Prefix = "Cat";
                //category.CategoryCode = $"{Prefix}-{category.CategoryId}";
                //_context.CategoryMasters.Update(category);
                //_context.SaveChanges();

                TempData["SuccessMessage"] = "Category saved successfully!";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Corporates = _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefault();

            if (ViewBag.Corporates != null)
            {
                int corporateid = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                    .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CompanyId.ToString(),
                        Text = c.CompanyName
                    })
                    .ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            var lastcode = _context.CategoryMasters.OrderByDescending(x => x.CategoryId)
                .Select(x => x.CategoryCode).FirstOrDefault();

            string newCode = "CAT0001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "CAT" + (num + 1).ToString("D4");
            }
            ViewBag.NewCategoryCode = newCode;

            if (category.Ref_CompanyId > 0)
            {
                ViewBag.Locations = _context.LocationMasters
                    .Where(l => l.Ref_CompanyId == category.Ref_CompanyId && l.IsActive)
                    .Select(l => new SelectListItem
                    {
                        Value = l.LocationId.ToString(),
                        Text = l.LocationName
                    })
                    .ToList();
            }
            else
            {
                ViewBag.Locations = new List<SelectListItem>();
            }

            return View("CreateCategory", category);
        }
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var category = _context.CategoryMasters.Find(id);
            if (category == null)
            {
                return NotFound();
            }

            ViewBag.Corporates = _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefault();
            if (ViewBag.Corporates != null)
            {
                int corporateid = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                        .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
                        .Select(c => new
                        {
                            c.CompanyId,
                            c.CompanyName,
                            c.CompanyCode
                        }).ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == category.Ref_CompanyId && l.IsActive == true)
                .ToList();
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(CategoryMaster category)
        {
            if (ModelState.IsValid)
            {
                category.ModifiedDate = DateTime.Now;
                _context.Update(category);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Category updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            var lastcode = _context.CategoryMasters.OrderByDescending(x => x.CategoryId)
                .Select(x => x.CategoryCode).FirstOrDefault();

            string newCode = "CAT0001"; // default first code
            if (!string.IsNullOrEmpty(lastcode))
            {
                int num = int.Parse(lastcode.Substring(3));
                newCode = "CAT" + (num + 1).ToString("D4");
            }
            ViewBag.NewCategoryCode = newCode;

            ViewBag.Corporates = _context.CorporateMasters
                                .Where(c => c.IsActive)
                                .FirstOrDefault();
            if (ViewBag.Corporates != null)
            {
                int corporateid = (int)ViewBag.Corporates.CorporateId;

                ViewBag.Companies = _context.CompanyMasters
                        .Where(c => c.Ref_CorporateId == corporateid && c.IsActive)
                        .ToList();
            }
            else
            {
                ViewBag.Companies = new List<SelectListItem>();
            }

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.Ref_CompanyId == category.Ref_CompanyId && l.IsActive == true)
                .ToList();
            return View(category);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.CategoryMasters.FindAsync(id);
            if (category != null)
            {
                _context.CategoryMasters.Remove(category);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Category deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }


        private List<SelectListItem> GetLookupOptionsByCode(string lookupCode)
        {
            var lookup = _context.Lookups
                .FirstOrDefault(l => l.LookupCode == lookupCode && l.Status == true);

            if (lookup != null)
            {
                var query = _context.LookupDetails
                    .Where(ld => ld.RefLookupId == lookup.id && ld.Status == true);

                //apply sorting
                if (!string.IsNullOrEmpty(lookup.SortOrder))
                {
                    if (lookup.SortOrder.ToUpper() == "DESC")
                    {
                        query = query.OrderByDescending(ld => ld.DetailName);
                    }
                    else
                    {
                        query = query.OrderBy(ld => ld.DetailName);
                    }
                }
                else
                {
                    query = query.OrderBy(ld => ld.DetailName);
                }

                return query.Select(ld => new SelectListItem
                {
                    Value = ld.Id.ToString(),
                    Text = ld.DetailName

                }).ToList();



            }

            return new List<SelectListItem>();
        }



    }
}
