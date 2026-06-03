using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Rotativa.AspNetCore;

namespace HRMS2.Controllers.EmployeeReports
{
    public class ArabicExperienceController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccessHelper;

        public ArabicExperienceController(HRMSDbContext context, UserAccessHelper userAccessHelper)
        {
            _context = context;
            _userAccessHelper = userAccessHelper;
        }

        public async Task<IActionResult> Index()
        {
            // Logged-in user allowed companies & locations
            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

            // Filtered employees 
            ViewBag.Employees = _context.Employees.Include(e => e.EmploymentDetails)
                .Where(e => allowedCompanies.Contains(e.EmploymentDetails.CompanyId)
                         && allowedLocations.Contains(e.EmploymentDetails.LocationId)).AsEnumerable()
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = (e.EmployeeCode) + " - " + (e.GetFullName()).Trim()
                })
                .OrderBy(e => e.Text)
                .ToList();

            // Default model
            return View(new ArabicExperienceCertificateVM
            {
                CertificateDate = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [HttpGet]
        public IActionResult GetEmployee(int id)
        {
            var emp = _context.Employees
                .Where(e => e.Id == id)
                .Select(e => new
                {
                    nameEn = e.GetFullName(),
                    nameAr = e.GetFullName(),
                    FromDate = e.EmploymentDetails.DateOfJoining,
                    ToDate = e.EmploymentDetails.ResignationDate,
                    designationEn = e.EmploymentDetails.Designation.DesignationName,
                    designationAr = e.EmploymentDetails.Designation.DesignationName
                })
                .FirstOrDefault();

            return Json(emp);
        }

        [HttpPost]
        public IActionResult GenerateArabicExperience(ArabicExperienceCertificateVM model)
        {
            return new ViewAsPdf("ArabicEnglishExperience", model)
            {
                FileName = "ArabicEnglishExperience.pdf",
                PageSize = Rotativa.AspNetCore.Options.Size.A4,
                PageMargins = new Rotativa.AspNetCore.Options.Margins(20, 20, 20, 20)
            };
        }
    }
}
