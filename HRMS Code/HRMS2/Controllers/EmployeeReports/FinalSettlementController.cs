using DocumentFormat.OpenXml.Wordprocessing;
using HRMS2.Data;
using HRMS2.Helpers;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Rotativa.AspNetCore;
using System.Linq;

namespace HRMS2.Controllers.EmployeeReports
{
    public class FinalSettlementController : Controller
    {
        private readonly HRMSDbContext _context;
        private readonly UserAccessHelper _userAccessHelper;
        public FinalSettlementController(HRMSDbContext context, UserAccessHelper userAccessHelper)
        {
            _context = context;
            _userAccessHelper = userAccessHelper;
        }
        public async Task<IActionResult> Index()
        {
            var allowedCompanies = await _userAccessHelper.GetAccessibleCompaniesAsync();
            var allowedLocations = await _userAccessHelper.GetAccessibleLocationsAsync();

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

            return View(new FinalSettlementVM
            {
                LetterDate = DateOnly.FromDateTime(DateTime.Today)
            });
        }


        [HttpGet]
        public IActionResult GetEmployee(int id)
        {
            var emp = _context.Employees
                .Where(x => x.Id == id)
                .Select(x => new
                {
                    employeeName = x.GetFullName(),
                    employeeCode = x.EmployeeCode,
                    lastWorkingDay = x.EmploymentDetails.ResignationDate,
                    companyName = x.EmploymentDetails.Company.CompanyName,
                }).FirstOrDefault();

            return Json(emp);
        }

        [HttpPost]
        public IActionResult GenerateFinalSettlement(FinalSettlementVM model)
        {
            return new ViewAsPdf("FinalSettlement", model)
            {
                FileName = $"Final_Settlement_{model.EmployeeCode}.pdf",
                PageSize = Rotativa.AspNetCore.Options.Size.A4,
                PageMargins = new Rotativa.AspNetCore.Options.Margins(0, 0, 0, 0),
                //CustomSwitches = "--enable-local-file-access --no-background"
            };
        }
        
    }
}
