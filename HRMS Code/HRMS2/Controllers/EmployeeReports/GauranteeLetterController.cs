using DocumentFormat.OpenXml.Drawing;
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Rotativa.AspNetCore;

namespace HRMS2.Controllers.EmployeeReports
{
    public class GauranteeLetterController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccessHelper;
        public GauranteeLetterController(HRMSDbContext context, UserAccessHelper userAccessHelper)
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
            return View(new GuaranteeLetterVM
            {
                DateOfIssue = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [HttpGet]
        public IActionResult GetEmployee(int id)
        {
            var emp = _context.Employees
                .Where(x => x.Id == id)
                .Select(x => new
                {
                    EmployeeName = x.GetFullName(),
                    x.EmployeeCode,
                    x.EmploymentDetails.CompanyId,
                    x.EmploymentDetails.Company.CompanyName,
                    x.EmploymentDetails.DesignationId,
                    x.EmploymentDetails.Designation.DesignationName,
                }).FirstOrDefault();

            if (emp == null)
                return NotFound();

            return Json(emp);
        }

        [HttpPost]
        public IActionResult GenerateGuaranteeLetter(GuaranteeLetterVM model)
        {
            return new ViewAsPdf("GuaranteeLetter", model)
            {
                FileName = "Guarantee_Letter.pdf",
                PageSize = Rotativa.AspNetCore.Options.Size.A4
            };
        }

    }
}
