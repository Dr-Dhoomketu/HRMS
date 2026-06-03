//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using System.Linq;

//namespace HRMS2.Controllers
//{
//    public class ApplicationLicenseController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public ApplicationLicenseController(HRMSDbContext context)
//        {
//            _context = context;
//        }

//        // ✅ GET: ApplicationLicense/Create
//        public IActionResult Create()
//        {
//            var model = new ApplicationLicense();

//            // Auto-fill corporate info
//            var corporate = _context.CorporateMasters
//                .Where(c => c.IsActive == true)
//                .OrderByDescending(c => c.CorporateId)
//                .FirstOrDefault();

//            if (corporate != null)
//            {
//                model.CorporateCode = corporate.CorporateCode;
//                // or model.CorporateName = corporate.CorporateName if preferred
//            }

//            // ✅ Auto-generate next license code
//            var lastLicense = _context.ApplicationLicenses
//                .OrderByDescending(l => l.LicenseID)
//                .FirstOrDefault();

//            string newLicenseCode = "LIC00001"; // default first code

//            if (lastLicense != null && !string.IsNullOrEmpty(lastLicense.LicenseCode))
//            {
//                string lastCode = lastLicense.LicenseCode.Replace("LIC", "");

//                if (int.TryParse(lastCode, out int lastNumber))
//                {
//                    newLicenseCode = "LIC" + (lastNumber + 1).ToString("D5");
//                }
//            }

//            model.LicenseCode = newLicenseCode;

//            return View(model);
//        }

//        // ✅ POST: ApplicationLicense/Create
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public IActionResult Create(ApplicationLicense license)
//        {
//            try
//            {
//                if (!ModelState.IsValid)
//                {
//                    TempData["ErrorMessage"] = "Please fix the validation errors below.";
//                    return View(license);
//                }

//                // Auto-fill corporate info
//                var corporate = _context.CorporateMasters
//                    .Where(c => c.IsActive == true)
//                    .OrderByDescending(c => c.CorporateId)
//                    .FirstOrDefault();

//                if (corporate != null)
//                {
//                    license.CorporateCode = corporate.CorporateCode;
//                }

//                // Auto-generate next LicenseCode
//                var lastLicense = _context.ApplicationLicenses
//                    .OrderByDescending(l => l.LicenseID)
//                    .FirstOrDefault();

//                string newLicenseCode = "LIC00001";

//                if (lastLicense != null && !string.IsNullOrEmpty(lastLicense.LicenseCode))
//                {
//                    string lastCode = lastLicense.LicenseCode.Replace("LIC", "");

//                    if (int.TryParse(lastCode, out int lastNumber))
//                    {
//                        newLicenseCode = "LIC" + (lastNumber + 1).ToString("D5");
//                    }
//                }

//                license.LicenseCode = newLicenseCode;

//                // Set audit fields
//                string currentUserId = HttpContext.Session.GetString("UserID") ?? "";

//                license.CreatedBy = currentUserId;
//                license.ModifiedBy = currentUserId;
//                license.CreatedDate = DateTime.Now;
//                license.ModifiedDate = DateTime.Now;

//                _context.ApplicationLicenses.Add(license);
//                _context.SaveChanges();

//                TempData["SuccessMessage"] = "License created successfully!";
//                return RedirectToAction(nameof(List));
//            }
//            catch (Exception ex)
//            {
//                TempData["ErrorMessage"] = $"Error: {ex.Message}";
//                return View(license);
//            }
//        }

//        // ✅ GET: ApplicationLicense/List
//        public IActionResult List()
//        {
//            var licenses = _context.ApplicationLicenses.ToList();
//            return View(licenses);
//        }

//        // ✅ GET: License details (for modal)
//        //public IActionResult GetLicense(int id)
//        //{
//        //    var license = _context.ApplicationLicenses
//        //        .FirstOrDefault(l => l.LicenseID == id);

//        //    if (license == null)
//        //        return NotFound();

//        //    return Json(license);
//        //}


//    }
//}


using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace HRMS2.Controllers
{
    public class ApplicationLicenseController : Controller
    {
        private readonly HRMSDbContext _context;

        public ApplicationLicenseController(HRMSDbContext context)
        {
            _context = context;
        }

        // ✅ GET: ApplicationLicense/Create
        public IActionResult Create()
        {
            var model = new ApplicationLicense();

            // Auto-fill corporate info
            var corporate = _context.CorporateMasters
                .Where(c => c.IsActive == true)
                .OrderByDescending(c => c.CorporateId)
                .FirstOrDefault();

            if (corporate != null)
            {
                model.CorporateCode = corporate.CorporateCode;
                // or model.CorporateName = corporate.CorporateName if preferred
            }

            // ✅ Auto-generate next license code
            var lastLicense = _context.ApplicationLicenses
                .OrderByDescending(l => l.LicenseID)
                .FirstOrDefault();

            string newLicenseCode = "LIC00001"; // default first code

            if (lastLicense != null && !string.IsNullOrEmpty(lastLicense.LicenseCode))
            {
                string lastCode = lastLicense.LicenseCode.Replace("LIC", "");

                if (int.TryParse(lastCode, out int lastNumber))
                {
                    newLicenseCode = "LIC" + (lastNumber + 1).ToString("D5");
                }
            }

            model.LicenseCode = newLicenseCode;

            return View(model);
        }

        // ✅ POST: ApplicationLicense/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ApplicationLicense license)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["ErrorMessage"] = "Please fix the validation errors below.";
                    return View(license);
                }

                // Auto-fill corporate info
                var corporate = _context.CorporateMasters
                    .Where(c => c.IsActive == true)
                    .OrderByDescending(c => c.CorporateId)
                    .FirstOrDefault();

                if (corporate != null)
                {
                    license.CorporateCode = corporate.CorporateCode;
                }

                // Auto-generate next LicenseCode
                var lastLicense = _context.ApplicationLicenses
                    .OrderByDescending(l => l.LicenseID)
                    .FirstOrDefault();

                string newLicenseCode = "LIC00001";

                if (lastLicense != null && !string.IsNullOrEmpty(lastLicense.LicenseCode))
                {
                    string lastCode = lastLicense.LicenseCode.Replace("LIC", "");

                    if (int.TryParse(lastCode, out int lastNumber))
                    {
                        newLicenseCode = "LIC" + (lastNumber + 1).ToString("D5");
                    }
                }

                license.LicenseCode = newLicenseCode;

                // Set audit fields
                string currentUserId = HttpContext.Session.GetString("UserID") ?? "";

                license.CreatedBy = currentUserId;
                license.ModifiedBy = currentUserId;
                license.CreatedDate = DateTime.Now;
                license.ModifiedDate = DateTime.Now;

                _context.ApplicationLicenses.Add(license);
                _context.SaveChanges();

                TempData["SuccessMessage"] = "License created successfully!";
                return RedirectToAction(nameof(List));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
                return View(license);
            }
        }

        // ✅ GET: ApplicationLicense/List
        public IActionResult List()
        {
            var licenses = _context.ApplicationLicenses.ToList();
            return View(licenses);
        }


        [HttpGet]
        public IActionResult Edit(int id)
        {
            var license = _context.ApplicationLicenses.Find(id);

            if (license == null)
            {
                return NotFound();
            }

            return View(license);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ApplicationLicense license)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fix the errors.";
                return View(license);
            }

            var existing = _context.ApplicationLicenses
                .FirstOrDefault(x => x.LicenseID == license.LicenseID);

            if (existing == null)
            {
                return NotFound();
            }

            // 🔸 Update fields manually (recommended)
            existing.CorporateCode = license.CorporateCode;
            existing.LicenseCode = license.LicenseCode;
            existing.NumberOfLicenseDays = license.NumberOfLicenseDays;
            existing.IssueDate = license.IssueDate;
            existing.ExpiryDate = license.ExpiryDate;
            existing.AnnualRenewalDate = license.AnnualRenewalDate;
            existing.IsActive = license.IsActive;
            existing.No_Of_Company = license.No_Of_Company;

            // 🔸 Audit fields
            string currentUserId = HttpContext.Session.GetString("UserID") ?? "";
            existing.ModifiedBy = currentUserId;
            existing.ModifiedDate = DateTime.Now;

            _context.Update(existing);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "License updated successfully!";
            return RedirectToAction(nameof(List));
        }

    }
}
