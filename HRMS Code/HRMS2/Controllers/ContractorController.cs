using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    public class ContractorController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        public readonly HRMSDbContext _context;
        public ContractorController(PermissionHelper permissionHelper, HRMSDbContext context)
        {
            _permissionHelper = permissionHelper;
            _context = context;
        }
        

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pageId = await _context.Pages
                .Where(p => p.PageName == "Contractor") 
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

            var contractors = canView
                ? await _context.ContractorMasters.ToListAsync()
                : new List<ContractorMaster>();

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanDelete = canDelete;
            ViewBag.CanView = canView;
            ViewBag.CanMasking = canMasking;

            return View(contractors);
        }


        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var lastCode = _context.ContractorMasters
                .OrderByDescending(x => x.ContractorId)
                .Select(x => x.ContractorCode)
                .FirstOrDefault();

            string newCode = "CONT0001"; // default first code

            if (!string.IsNullOrEmpty(lastCode))
            {
                int num = int.Parse(lastCode.Substring(4));
                newCode = "CONT" + (num + 1).ToString("D4");
            }

            ViewBag.NewContractorCode = newCode;

            //ViewBag.Locations = _context.LocationMasters.ToList();

            // Get Contractor Employees
            var contractorEmployees = (from e in _context.Employees
                                       join ld in _context.LookupDetails
                                           on e.EmploymentDetails.EmploymentType equals ld.Id.ToString()
                                       where ld.DetailName == "Contractor"
                                       select new
                                       {
                                           FullName = e.GetFullName()
                                       }).ToList();

            ViewBag.ContractorEmployees = contractorEmployees;

            return View();
        }
        

        [HttpPost]
        public async Task<IActionResult> Create(ContractorMaster contractor)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    if (contractor.ContractFile != null && contractor.ContractFile.Length > 0)
                    {
                        string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "contracts");
                        if (!Directory.Exists(uploadDir))
                            Directory.CreateDirectory(uploadDir);

                        string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(contractor.ContractFile.FileName);
                        string filePath = Path.Combine(uploadDir, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await contractor.ContractFile.CopyToAsync(stream);
                        }

                        contractor.ContractFilePath = "/uploads/contracts/" + uniqueFileName;
                    }

                    contractor.CreatedDate = DateTime.Now;
                    _context.Add(contractor);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Contractor saved successfully!";

                    

                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = "Error while saving contractor: " + ex.Message;
                }
            }

            //ViewBag.Locations = _context.LocationMasters.ToList();

            // Get Contractor Employees
            var contractorEmployees = (from e in _context.Employees
                                       join ld in _context.LookupDetails
                                           on e.EmploymentDetails.EmploymentType equals ld.Id.ToString()
                                       where ld.DetailName == "Contractor"
                                       select new
                                       {
                                           FullName = e.GetFullName()
                                       }).ToList();

            ViewBag.ContractorEmployees = contractorEmployees;

            var lastCode = _context.ContractorMasters.OrderByDescending(x => x.ContractorId).Select(x => x.ContractorCode).FirstOrDefault();
            string newCode = "CONT0001";
            if (!string.IsNullOrEmpty(lastCode))
            {
                int num = int.Parse(lastCode.Substring(4));
                newCode = "CONT" + (num + 1).ToString("D4");
            }
            ViewBag.NewContractorCode = newCode;

            return View(contractor);
        }


        [HttpGet]
        public IActionResult Edit(int id)
        {
            var contractor = _context.ContractorMasters.Find(id);
            if (contractor == null)
            {
                return NotFound();
            }

            //ViewBag.Locations = _context.LocationMasters.ToList();

            // Get Contractor Employees
            var contractorEmployees = (from e in _context.Employees
                                       join ld in _context.LookupDetails
                                           on e.EmploymentDetails.EmploymentType equals ld.Id.ToString()
                                       where ld.DetailName == "Contractor"
                                       select new
                                       {
                                           FullName = e.GetFullName()
                                       }).ToList();

            ViewBag.ContractorEmployees = contractorEmployees;

            return View(contractor);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, ContractorMaster contractor)
        {
            if (id != contractor.ContractorId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                if (contractor.ContractFile != null && contractor.ContractFile.Length > 0)
                {
                    string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "contracts");
                    if (!Directory.Exists(uploadDir))
                        Directory.CreateDirectory(uploadDir);

                    string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(contractor.ContractFile.FileName);
                    string filePath = Path.Combine(uploadDir, uniqueFileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                         contractor.ContractFile.CopyToAsync(stream);
                    }

                    contractor.ContractFilePath = "/uploads/contracts/" + uniqueFileName;
                }

                _context.Update(contractor);
                TempData["SuccessMessage"] = "Contractor updated successfully!";
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }

            //ViewBag.Locations = _context.LocationMasters.ToList();

            // Get Contractor Employees
            var contractorEmployees = (from e in _context.Employees
                                       join ld in _context.LookupDetails
                                           on e.EmploymentDetails.EmploymentType equals ld.Id.ToString()
                                       where ld.DetailName == "Contractor"
                                       select new
                                       {
                                           FullName = e.GetFullName()
                                       }).ToList();

            ViewBag.ContractorEmployees = contractorEmployees;

            return View(contractor);
        }

        //[HttpGet]
        //public async Task<IActionResult> Delete(int id)
        //{
        //    var contractor = await _context.ContractorMasters.FindAsync(id);
        //    if (contractor != null)
        //    {
        //        _context.ContractorMasters.Remove(contractor);
        //        await _context.SaveChangesAsync();
        //        TempData["SuccessMessage"] = "Contractor deleted successfully.";
        //    }

        //    return RedirectToAction(nameof(Index));
        //}
   
    }
}
