using System.Linq.Dynamic.Core;
using System.Security.Claims;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers
{
    [Authorize]
    public class EmployeesController : Controller
    {
        private readonly PermissionHelper _permissionHelper;
        private readonly HRMSDbContext _db;
        private readonly NumberSeriesCodeGeneratorService _numberSeriesCodeGeneratorService;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IDropdownService _dropdownService;
        private readonly IGraceService _graceService;

        public EmployeesController(
            HRMSDbContext db,
            PermissionHelper permissionHelper,
            NumberSeriesCodeGeneratorService numberSeriesCodeGeneratorService,
            IWebHostEnvironment webHostEnvironment,
            IDropdownService dropdownService,
            IGraceService graceService)
        {
            _db = db;
            _permissionHelper = permissionHelper;
            _numberSeriesCodeGeneratorService = numberSeriesCodeGeneratorService;
            _webHostEnvironment = webHostEnvironment;
            _graceService = graceService;
            _dropdownService = dropdownService;
        }
        #region Index Page
        public async Task<IActionResult> Index()
        {
            var pageId = await _db.Pages
                .Where(p => p.PageName == "Employees")
                .Select(p => p.PageID)
                .FirstOrDefaultAsync();

            if (pageId == Guid.Empty)
                return NotFound("Page not found.");
            var canAdd = await _permissionHelper.HasPermissionAsync(pageId, 1);
            //var canDelete = await _permissionHelper.HasPermissionAsync(pageId, 2);
            var canEdit = await _permissionHelper.HasPermissionAsync(pageId, 3);
            var canView = await _permissionHelper.HasPermissionAsync(pageId, 4);
            var canNoAccess = await _permissionHelper.HasPermissionAsync(pageId, 5);
            var canFullAccess = await _permissionHelper.HasPermissionAsync(pageId, 6);

            if (canNoAccess)
                return RedirectToAction("AccessDenied", "Login");

            if (canFullAccess)
                canAdd = canEdit = canView = true;

            ViewBag.CanAdd = canAdd;
            ViewBag.CanEdit = canEdit;
            ViewBag.CanAdd = ViewBag.CanEdit = ViewBag.CanView = ViewBag.canDelete = true;
            return View();
        }
        #endregion
        #region Employee Details
        public async Task<IActionResult> EmployeeDetails(int? id)
        {
            if (id.HasValue && id == 0)
                return NotFound();
            Employee? employee;
            if (id.HasValue)
            {
                employee = await _db.Employees.FirstOrDefaultAsync(x => x.Id == id);
                if (employee == null)
                    return NotFound();
                await LoadEmployeeViewData(employee.Id, employee.CurrentAddress?.Country, employee.CurrentAddress?.State, employee.PermanentAddress?.Country, employee.PermanentAddress?.State);
            }
            else
            {
                var count = _db.Employees.Where(x => x.Status == "Active").Count();
                var applowed = _db.ApplicationLicenses.FirstOrDefault(x => x.IsActive)?.NumberOfUsers;
                if (count < applowed)
                {
                    employee = new();
                    employee.EmployeeCode = "ETempCode";
                }
                else
                {
                    TempData["ErrorMessage"] = "User limit exceeded. Contact VTS Team!!";
                    return RedirectToAction(nameof(Index));
                }
            }
            await LoadEmployeeViewData(employee.Id, null, null, null, null);
            return View(employee);
        }

        [HttpPost]
        public async Task<IActionResult> SaveEmployeeDetails(Employee data, IFormFile? GovernmentIdDocument, IFormFile? EmployeePhoto)
        {
            try
            {
                string wwwRootPath = _webHostEnvironment.WebRootPath;
                string comp_doc_path = null;
                string comp_photo_path = null;
                if (GovernmentIdDocument != null && EmployeePhoto != null)
                {
                    var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
                    var allowedMimeTypes = new[] { "application/pdf", "image/jpg", "image/jpeg", "image/png" };

                    string docfileExtension = Path.GetExtension(GovernmentIdDocument.FileName).ToLowerInvariant();
                    string photofileExtension = Path.GetExtension(EmployeePhoto.FileName).ToLowerInvariant();
                    string mimeType = GovernmentIdDocument.ContentType;

                    if (!allowedExtensions.Contains(docfileExtension) || !allowedMimeTypes.Contains(mimeType))
                    {
                        ModelState.AddModelError("GovernmentIdDocumentPath", "File type not supported (Only pdf, jpg, jpeg and png are supported).");
                    }
                    if (!allowedExtensions.Contains(photofileExtension) || !allowedMimeTypes.Contains(mimeType))
                    {
                        ModelState.AddModelError("EmployeePhotoPath", "File type not supported (Only pdf, jpg, jpeg and png are supported).");
                    }

                    long maxFileSize = 1 * 1024 * 1024; // 1MB in bytes
                    if (GovernmentIdDocument.Length > maxFileSize)
                    {
                        ModelState.AddModelError("GovernmentIdDocumentPath", "File size must not exceed 1MB.");

                    }
                    if (EmployeePhoto.Length > maxFileSize)
                    {
                        ModelState.AddModelError("EmployeePhotoPath", "File size must not exceed 1MB.");

                    }
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "Employee", "Documents");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }
                    string docfileName = Guid.NewGuid().ToString() + Path.GetExtension(GovernmentIdDocument.FileName);
                    string docfullPath = Path.Combine(uploadsFolder, docfileName);
                    string photofileName = Guid.NewGuid().ToString() + Path.GetExtension(EmployeePhoto.FileName);
                    string photofullPath = Path.Combine(uploadsFolder, photofileName);
                    using (var stream = new FileStream(docfullPath, FileMode.Create))
                    {
                        await GovernmentIdDocument.CopyToAsync(stream);
                    }
                    using (var stream = new FileStream(photofullPath, FileMode.Create))
                    {
                        await EmployeePhoto.CopyToAsync(stream);
                    }
                    comp_doc_path = Path.Combine("Employee", "Documents", docfileName).Replace("\\", "/");
                    comp_photo_path = Path.Combine("Employee", "Documents", photofileName).Replace("\\", "/");
                    data.GovernmentIdDocumentPath = comp_doc_path;
                    data.EmployeePhotoPath = comp_photo_path;
                }
                if (_db.Employees.AnyAsync(e => e.GovernmentIdNumber == data.GovernmentIdNumber && e.Id != data.Id && e.Status == "Active").Result)
                {
                    ModelState.AddModelError("GovernmentIdNumber", "An employee with the same Government ID Number already exists.");
                }
                if (_db.Employees.AnyAsync(e => e.ContactNumber == data.ContactNumber && e.Id != data.Id && e.Status == "Active").Result)
                {
                    ModelState.AddModelError("ContactNumber", "An employee with the same Contact Number already exists.");
                }
                if (!ModelState.IsValid)
                {
                    await LoadEmployeeViewData(data.Id, data.CurrentAddress.Country, data.CurrentAddress.State, data.PermanentAddress.Country, data.PermanentAddress.State);
                    return View("EmployeeDetails", data);
                }
                if (data.Id != 0)
                {
                    data.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    data.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(data);
                }
                else
                {
                    data.EmployeeCode = "ETempCode";
                    data.CreatedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    data.CreatedDate = DateTime.Now;
                    data.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    data.ModifiedDate = DateTime.Now;
                    await _db.Employees.AddAsync(data);
                }
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(EmploymentDetails), new { employeeId = data.Id });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        [HttpPost]
        public async Task<IActionResult> ToggleEmployeeStatus(int id)
        {
            var employee = await _db.Employees.FindAsync(id);

            if (employee == null)
                return NotFound(new { message = "Employee not found" });

            employee.Status = employee.Status == "Active" ? "Inactive" : "Active";
            employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            employee.ModifiedDate = DateTime.Now;

            await _db.SaveChangesAsync();

            return Ok(new { message = $"Employee {employee.Status.ToLower()} successfully" });
        }
        #endregion
        #region Employment Details
        public async Task<IActionResult> EmploymentDetails(int? employeeId)
        {
            if (employeeId == 0 || employeeId == null)
                return NotFound();
            var employee = _db.Employees.Include(x => x.EmploymentDetails).FirstOrDefault(x => x.Id == employeeId);
            if (employee == null)
                return NotFound();
            if (employee.EmploymentDetails == null)
            {
                employee.EmploymentDetails = new EmploymentDetails();
                employee.EmploymentDetails.EmployeeId = employee.Id;
            }

            await LoadEmploymentViewData(employee.Id);
            return View(employee.EmploymentDetails);
        }

        [HttpPost]
        public async Task<IActionResult> SaveEmploymentDetails(EmploymentDetails data)
        {
            try
            {
                if (data.DateOfJoining.HasValue && data.ConfirmationDate.HasValue)
                {
                    if (data.ConfirmationDate < data.DateOfJoining)
                    {
                        ModelState.AddModelError("ConfirmationDate", "Confirmation Date cannot be before Date of Joining.");
                    }
                }
                if (data.ResignationDate.HasValue && data.LastWorkingDate.HasValue)
                {
                    if (data.LastWorkingDate < data.ResignationDate)
                    {
                        ModelState.AddModelError("LastWorkingDate", "Last Working Date cannot be before Resignation Date.");
                    }
                }
                if (data.DateOfJoining.HasValue && data.ResignationDate.HasValue)
                {
                    if (data.ResignationDate < data.DateOfJoining)
                    {
                        ModelState.AddModelError("ResignationDate", "Resignation Date cannot be before Date of Joining.");
                    }
                }
                if (data.DateOfJoining.HasValue && data.LastWorkingDate.HasValue)
                {
                    if (data.LastWorkingDate < data.DateOfJoining)
                    {
                        ModelState.AddModelError("LastWorkingDate", "Last Working Date cannot be before Date of Joining.");
                    }
                }
                if (!ModelState.IsValid)
                {
                    await LoadEmploymentViewData(data.EmployeeId);
                    return View("EmploymentDetails", data);
                }
                var employee = await _db.Employees.FindAsync(data.EmployeeId);
                if (employee != null)
                {
                    employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    employee.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(employee);
                }
                if (data.Id != 0)
                {
                    _db.EmploymentDetails.Update(data);
                }
                else
                {
                    var result = await _numberSeriesCodeGeneratorService.GetNextCodeReadOnlyAsync(data.CompanyId, data.LocationId, "Employee", DateTime.Now);
                    if (result.Success)
                    {
                        if (employee != null)
                        {
                            employee.EmployeeCode = result.Code;
                            var seqResult = await _numberSeriesCodeGeneratorService.UpdateNumberSeriesSequenceAsync(result.NumberSeriesId, employee.EmployeeCode);
                            if (!seqResult.Success)
                            {
                                TempData["Error"] = "Error updating Employee Code. Contact IT Team!!";
                            }
                        }
                    }
                    await _db.EmploymentDetails.AddAsync(data);
                }

                GracePeriod? grace = await _db.GracePeriods.FirstOrDefaultAsync(x => x.EmployeeId == data.EmployeeId);
                if (grace == null)
                {
                    await _graceService.UpdateEmployeeGrace(data.EmployeeId);
                }
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(EmergencyContactDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        #endregion
        #region Emergency Contact Details
        public async Task<IActionResult> EmergencyContactDetails(int? employeeId)
        {
            if (employeeId == 0 || employeeId == null)
                return NotFound();
            var employee = _db.Employees.Include(x => x.EmergencyContacts).FirstOrDefault(x => x.Id == employeeId);
            if (employee == null)
                return NotFound();
            if (employee.EmergencyContacts == null)
            {
                employee.EmergencyContacts = new EmployeeEmergencyContactDetails();
                employee.EmergencyContacts.EmployeeId = employee.Id;
            }
            await LoadEmergencyContactViewData(employee.Id);
            return View(employee.EmergencyContacts);
        }
        [HttpPost]
        public async Task<IActionResult> SaveEmergencyContactDetails(EmployeeEmergencyContactDetails data)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    await LoadEmergencyContactViewData(data.EmployeeId);
                    return View("EmergencyContactDetails", data);
                }
                var employee = await _db.Employees.FindAsync(data.EmployeeId);
                if (employee != null)
                {
                    employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    employee.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(employee);
                }
                if (data.Id != 0)
                {
                    _db.EmployeeEmergencyContactDetails.Update(data);
                }
                else
                {
                    await _db.EmployeeEmergencyContactDetails.AddAsync(data);
                }
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(QualificationDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        #endregion
        #region Qualification Details
        public async Task<IActionResult> QualificationDetails(int? employeeId)
        {
            if (!employeeId.HasValue)
                return NotFound();
            var employee = _db.Employees.FirstOrDefault(e => e.Id == employeeId.Value);
            if (employee == null)
                return NotFound();
            await LoadQualificationViewData(employee.Id);
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> SaveQualificationDetails(EmployeeQualifications data, IFormFile? file_input)
        {
            if (data.From > data.To)
            {
                ModelState.AddModelError("To", "To Year can't be before From Year.");
            }
            if (!ModelState.IsValid)
            {
                await LoadQualificationViewData(data.EmployeeId);
                return View("QualificationDetails");
            }
            try
            {
                string wwwRootPath = _webHostEnvironment.WebRootPath;
                string comp_file_path = null;
                if (file_input != null)
                {
                    var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
                    var allowedMimeTypes = new[] { "application/pdf", "image/jpg", "image/jpeg", "image/png" };

                    string fileExtension = Path.GetExtension(file_input.FileName).ToLowerInvariant();
                    string mimeType = file_input.ContentType;

                    if (!allowedExtensions.Contains(fileExtension) || !allowedMimeTypes.Contains(mimeType))
                    {
                        ModelState.AddModelError("CertificatePath", "File type not supported (Only pdf, jpg, jpeg and png are supported).");
                        await LoadQualificationViewData(data.EmployeeId);
                        return View("QualificationDetails");

                    }

                    long maxFileSize = 1 * 1024 * 1024; // 1MB in bytes
                    if (file_input.Length > maxFileSize)
                    {
                        ModelState.AddModelError("CertificatePath", "File size must not exceed 1MB.");
                        await LoadQualificationViewData(data.EmployeeId);
                        return View("QualificationDetails");

                    }
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "Employee", "Qualifications");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file_input.FileName);
                    string fullPath = Path.Combine(uploadsFolder, fileName);
                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await file_input.CopyToAsync(stream);
                    }
                    comp_file_path = Path.Combine("Employee", "Qualifications", fileName).Replace("\\", "/");
                }
                var employee = await _db.Employees.FindAsync(data.EmployeeId);
                if (employee != null)
                {
                    employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    employee.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(employee);
                }
                if (data.Id != 0)
                {
                    if (!string.IsNullOrEmpty(comp_file_path))
                    {
                        if (!string.IsNullOrEmpty(data.CertificatePath))
                        {
                            string oldFilePath = Path.Combine(
                                _webHostEnvironment.WebRootPath,
                                data.CertificatePath.Replace("/", Path.DirectorySeparatorChar.ToString())
                            );

                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }
                        data.CertificatePath = comp_file_path;
                    }
                    _db.EmployeeQualifications.Update(data);
                    await _db.SaveChangesAsync();
                }
                else
                {
                    data.CertificatePath = comp_file_path;
                    await _db.EmployeeQualifications.AddAsync(data);
                    await _db.SaveChangesAsync();
                }
                return RedirectToAction(nameof(QualificationDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        public async Task<IActionResult> EditQualificationDetails(int id)
        {
            var qualification = _db.EmployeeQualifications
                .FirstOrDefault(q => q.Id == id);

            await LoadQualificationViewData(qualification.EmployeeId);

            return View("QualificationDetails", qualification);
        }
        public async Task<IActionResult> DeleteQualicationDetails(int id)
        {
            try
            {
                var data = _db.EmployeeQualifications.Find(id);
                if (!string.IsNullOrEmpty(data.CertificatePath))
                {
                    string oldFilePath = Path.Combine(
                        _webHostEnvironment.WebRootPath,
                        data.CertificatePath.Replace("/", Path.DirectorySeparatorChar.ToString())
                    );

                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }
                _db.EmployeeQualifications.Remove(data);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(QualificationDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }

        }
        #endregion
        #region Experience Details
        public async Task<IActionResult> ExperienceDetails(int? employeeId)
        {
            if (!employeeId.HasValue)
                return NotFound();
            var employee = _db.Employees.FirstOrDefault(e => e.Id == employeeId.Value);
            if (employee == null)
                return NotFound();
            await LoadExperienceViewData(employee.Id);
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> SaveExperienceDetails(EmployeeExperiences data, IFormFile? file_input)
        {
            if (data.From > data.To)
            {
                ModelState.AddModelError("To", "To Date can't be before From Date.");
            }
            if (!ModelState.IsValid)
            {
                await LoadExperienceViewData(data.EmployeeId);
                return View("ExperienceDetails");
            }
            try
            {
                string wwwRootPath = _webHostEnvironment.WebRootPath;
                string comp_file_path = null;
                if (file_input != null)
                {
                    var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
                    var allowedMimeTypes = new[] { "application/pdf", "image/jpg", "image/jpeg", "image/png" };

                    string fileExtension = Path.GetExtension(file_input.FileName).ToLowerInvariant();
                    string mimeType = file_input.ContentType;

                    if (!allowedExtensions.Contains(fileExtension) || !allowedMimeTypes.Contains(mimeType))
                    {
                        ModelState.AddModelError("CertificatePath", "File type not supported (Only pdf, jpg, jpeg and png are supported).");
                        await LoadExperienceViewData(data.EmployeeId);
                        return View("ExperienceDetails");

                    }

                    long maxFileSize = 1 * 1024 * 1024; // 1MB in bytes
                    if (file_input.Length > maxFileSize)
                    {
                        ModelState.AddModelError("CertificatePath", "File size must not exceed 1MB.");
                        await LoadExperienceViewData(data.EmployeeId);
                        return View("ExperienceDetails");

                    }
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "Employee", "Experiences");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file_input.FileName);
                    string fullPath = Path.Combine(uploadsFolder, fileName);
                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await file_input.CopyToAsync(stream);
                    }
                    comp_file_path = Path.Combine("Employee", "Experiences", fileName).Replace("\\", "/");
                }
                var employee = await _db.Employees.FindAsync(data.EmployeeId);
                if (employee != null)
                {
                    employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    employee.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(employee);
                }
                if (data.Id != 0)
                {
                    if (!string.IsNullOrEmpty(comp_file_path))
                    {
                        if (!string.IsNullOrEmpty(data.CertificatePath))
                        {
                            string oldFilePath = Path.Combine(
                                _webHostEnvironment.WebRootPath,
                                data.CertificatePath.Replace("/", Path.DirectorySeparatorChar.ToString())
                            );

                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }
                        data.CertificatePath = comp_file_path;
                    }
                    _db.EmployeeExperiences.Update(data);
                    await _db.SaveChangesAsync();
                }
                else
                {
                    data.CertificatePath = comp_file_path;
                    await _db.EmployeeExperiences.AddAsync(data);
                    await _db.SaveChangesAsync();
                }
                return RedirectToAction(nameof(ExperienceDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        public async Task<IActionResult> EditExperienceDetails(int id)
        {
            var experiences = _db.EmployeeExperiences
                .FirstOrDefault(q => q.Id == id);

            await LoadExperienceViewData(experiences.EmployeeId);

            return View("ExperienceDetails", experiences);
        }
        public async Task<IActionResult> DeleteExperienceDetails(int id)
        {
            try
            {
                var data = _db.EmployeeExperiences.Find(id);
                if (!string.IsNullOrEmpty(data.CertificatePath))
                {
                    string oldFilePath = Path.Combine(
                        _webHostEnvironment.WebRootPath,
                        data.CertificatePath.Replace("/", Path.DirectorySeparatorChar.ToString())
                    );

                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }
                _db.EmployeeExperiences.Remove(data);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(ExperienceDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        #endregion
        #region Relative Details
        public async Task<IActionResult> RelativeDetails(int? employeeId)
        {
            if (!employeeId.HasValue)
                return NotFound();
            var employee = _db.Employees.FirstOrDefault(e => e.Id == employeeId.Value);
            if (employee == null)
                return NotFound();
            await LoadRelativeViewData(employee.Id);
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> SaveRelativeDetails(EmployeeRelatives data)
        {
            if (!ModelState.IsValid)
            {
                await LoadRelativeViewData(data.EmployeeId);
                return View("RelativeDetails");
            }
            try
            {
                var employee = await _db.Employees.FindAsync(data.EmployeeId);
                if (employee != null)
                {
                    employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    employee.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(employee);
                }
                if (data.Id != 0)
                {
                    _db.EmployeeRelatives.Update(data);
                    await _db.SaveChangesAsync();
                }
                else
                {
                    await _db.EmployeeRelatives.AddAsync(data);
                    await _db.SaveChangesAsync();
                }
                return RedirectToAction(nameof(RelativeDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        public async Task<IActionResult> EditRelativeDetails(int id)
        {
            var relatives = _db.EmployeeRelatives
                .FirstOrDefault(q => q.Id == id);

            await LoadRelativeViewData(relatives.EmployeeId);

            return View("RelativeDetails", relatives);
        }
        public async Task<IActionResult> DeleteRelativeDetails(int id)
        {
            try
            {
                var data = _db.EmployeeRelatives.Find(id);
                _db.EmployeeRelatives.Remove(data);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(RelativeDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        #endregion
        #region Bank Detais
        public async Task<IActionResult> BankDetails(int? employeeId)
        {
            if (employeeId == 0 || employeeId == null)
                return NotFound();
            var employee = _db.Employees.Include(x => x.BankDetails).FirstOrDefault(x => x.Id == employeeId);
            if (employee == null)
                return NotFound();
            if (employee.BankDetails == null)
            {
                employee.BankDetails = new EmployeeBankDetails();
                employee.BankDetails.EmployeeId = employee.Id;
            }
            await LoadBankViewData();
            return View(employee.BankDetails);
        }
        [HttpPost]
        public async Task<IActionResult> SaveBankDetails(EmployeeBankDetails data)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    await LoadBankViewData();
                    return View("BankDetails", data);
                }
                var employee = await _db.Employees.FindAsync(data.EmployeeId);
                if (employee != null)
                {
                    employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    employee.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(employee);
                }
                if (data.Id != 0)
                {
                    _db.EmployeeBankDetails.Update(data);
                }
                else
                {
                    await _db.EmployeeBankDetails.AddAsync(data);
                }
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(DocumentDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        #endregion
        #region Employee Documents Upload
        public async Task<IActionResult> DocumentDetails(int? employeeId)
        {
            if (!employeeId.HasValue)
                return NotFound();
            var employee = _db.Employees.FirstOrDefault(e => e.Id == employeeId.Value);
            if (employee == null)
                return NotFound();
            await LoadDocumentViewData(employee.Id);
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> SaveDocumentDetails(EmployeeDocuments data, IFormFile? file_input)
        {
            if (!ModelState.IsValid)
            {
                await LoadDocumentViewData(data.EmployeeId);
                return View("DocumentDetails");
            }
            try
            {
                string wwwRootPath = _webHostEnvironment.WebRootPath;
                string comp_file_path = null;
                if (file_input != null)
                {
                    var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
                    var allowedMimeTypes = new[] { "application/pdf", "image/jpg", "image/jpeg", "image/png" };

                    string fileExtension = Path.GetExtension(file_input.FileName).ToLowerInvariant();
                    string mimeType = file_input.ContentType;

                    if (!allowedExtensions.Contains(fileExtension) || !allowedMimeTypes.Contains(mimeType))
                    {
                        ModelState.AddModelError("DocumentPath", "File type not supported (Only pdf, jpg, jpeg and png are supported).");
                        await LoadDocumentViewData(data.EmployeeId);
                        return View("DocumentDetails");

                    }

                    long maxFileSize = 1 * 1024 * 1024; // 1MB in bytes
                    if (file_input.Length > maxFileSize)
                    {
                        ModelState.AddModelError("DocumentPath", "File size must not exceed 1MB.");
                        await LoadDocumentViewData(data.EmployeeId);
                        return View("DocumentDetails");

                    }
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "Employee", "Documents");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file_input.FileName);
                    string fullPath = Path.Combine(uploadsFolder, fileName);
                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await file_input.CopyToAsync(stream);
                    }
                    comp_file_path = Path.Combine("Employee", "Documents", fileName).Replace("\\", "/");
                }
                var employee = await _db.Employees.FindAsync(data.EmployeeId);
                if (employee != null)
                {
                    employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    employee.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(employee);
                }
                if (data.Id != 0)
                {
                    if (!string.IsNullOrEmpty(comp_file_path))
                    {
                        if (!string.IsNullOrEmpty(data.DocumentPath))
                        {
                            string oldFilePath = Path.Combine(
                                _webHostEnvironment.WebRootPath,
                                data.DocumentPath.Replace("/", Path.DirectorySeparatorChar.ToString())
                            );

                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }
                        data.DocumentPath = comp_file_path;
                    }
                    _db.EmployeeDocuments.Update(data);
                    await _db.SaveChangesAsync();
                }
                else
                {
                    data.DocumentPath = comp_file_path;
                    await _db.EmployeeDocuments.AddAsync(data);
                    await _db.SaveChangesAsync();
                }
                return RedirectToAction(nameof(DocumentDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        public async Task<IActionResult> EditDocumentDetails(int id)
        {
            var docs = _db.EmployeeDocuments
                .FirstOrDefault(q => q.Id == id);
            await LoadDocumentViewData(docs.EmployeeId);

            return View("DocumentDetails", docs);
        }
        public async Task<IActionResult> DeleteDocumentDetails(int id)
        {
            try
            {
                var data = _db.EmployeeDocuments.Find(id);
                if (!string.IsNullOrEmpty(data.DocumentPath))
                {
                    string oldFilePath = Path.Combine(
                        _webHostEnvironment.WebRootPath,
                        data.DocumentPath.Replace("/", Path.DirectorySeparatorChar.ToString())
                    );

                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }
                _db.EmployeeDocuments.Remove(data);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(DocumentDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
        #endregion
        #region Vaccination Details
        public async Task<IActionResult> VaccinationDetails(int? employeeId)
        {
            if (!employeeId.HasValue)
                return NotFound();
            var employee = _db.Employees.FirstOrDefault(e => e.Id == employeeId.Value);
            if (employee == null)
                return NotFound();
            await LoadVaccinationViewData(employee.Id);
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> SaveVaccinationDetails(EmployeeVaccinations data, IFormFile? file_input)
        {
            if (!ModelState.IsValid)
            {
                await LoadVaccinationViewData(data.EmployeeId);
                return View("VaccinationDetails");
            }
            try
            {
                string wwwRootPath = _webHostEnvironment.WebRootPath;
                string comp_file_path = null;
                if (file_input != null)
                {
                    var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
                    var allowedMimeTypes = new[] { "application/pdf", "image/jpg", "image/jpeg", "image/png" };

                    string fileExtension = Path.GetExtension(file_input.FileName).ToLowerInvariant();
                    string mimeType = file_input.ContentType;

                    if (!allowedExtensions.Contains(fileExtension) || !allowedMimeTypes.Contains(mimeType))
                    {
                        ModelState.AddModelError("CertificatePath", "File type not supported (Only pdf, jpg, jpeg and png are supported).");
                        await LoadVaccinationViewData(data.EmployeeId);
                        return View("VaccinationDetails");

                    }

                    long maxFileSize = 1 * 1024 * 1024; // 1MB in bytes
                    if (file_input.Length > maxFileSize)
                    {
                        ModelState.AddModelError("CertificatePath", "File size must not exceed 1MB.");
                        await LoadVaccinationViewData(data.EmployeeId);
                        return View("VaccinationDetails");

                    }
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "Employee", "Vaccinations");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file_input.FileName);
                    string fullPath = Path.Combine(uploadsFolder, fileName);
                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await file_input.CopyToAsync(stream);
                    }
                    comp_file_path = Path.Combine("Employee", "Vaccinations", fileName).Replace("\\", "/");
                }
                var employee = await _db.Employees.FindAsync(data.EmployeeId);
                if (employee != null)
                {
                    employee.ModifiedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                    employee.ModifiedDate = DateTime.Now;
                    _db.Employees.Update(employee);
                }
                if (data.Id != 0)
                {
                    if (!string.IsNullOrEmpty(comp_file_path))
                    {
                        if (!string.IsNullOrEmpty(data.CertificatePath))
                        {
                            string oldFilePath = Path.Combine(
                                _webHostEnvironment.WebRootPath,
                                data.CertificatePath.Replace("/", Path.DirectorySeparatorChar.ToString())
                            );

                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }
                        data.CertificatePath = comp_file_path;
                    }
                    _db.EmployeeVaccinations.Update(data);
                    await _db.SaveChangesAsync();
                }
                else
                {
                    data.CertificatePath = comp_file_path;
                    await _db.EmployeeVaccinations.AddAsync(data);
                    await _db.SaveChangesAsync();
                }
                return RedirectToAction(nameof(VaccinationDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        public async Task<IActionResult> EditVaccinationDetails(int id)
        {
            var vaccine = _db.EmployeeVaccinations
                .FirstOrDefault(q => q.Id == id);

            await LoadVaccinationViewData(vaccine.EmployeeId);

            return View("VaccinationDetails", vaccine);
        }
        public async Task<IActionResult> DeleteVaccinationDetails(int id)
        {
            try
            {
                var data = _db.EmployeeVaccinations.Find(id);
                var empId = data.EmployeeId;
                if (!string.IsNullOrEmpty(data.CertificatePath))
                {
                    string oldFilePath = Path.Combine(
                        _webHostEnvironment.WebRootPath,
                        data.CertificatePath.Replace("/", Path.DirectorySeparatorChar.ToString())
                    );

                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }
                _db.EmployeeVaccinations.Remove(data);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(VaccinationDetails), new { employeeId = data.EmployeeId });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }

        }
        #endregion
        #region Transfer
        public IActionResult Transfer(int? id)
        {
            var emp = _db.Employees
                .Include(x => x.EmploymentDetails)
                .Include(x => x.EmploymentDetails.Company)
                .Include(x => x.EmploymentDetails.Location)
                .Include(x => x.EmploymentDetails.Department)
                .Include(x => x.EmploymentDetails.Designation)
                .FirstOrDefault(x => x.Id == id);
            ViewBag.Company = _db.CompanyMasters
                .Where(c => c.IsActive).Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName
                }).ToList();
            return View(emp);
        }

        [HttpPost]
        public async Task<IActionResult> Transfer(int EmployeeId, int CompanyId, int LocationId, int? DepartmentId, int? DesignationId, int? EmployeeCategoryId, int? SalaryCategoryId, int? GradeId, int? ReportingManagerId, int? HODId)
        {
            var emp = await _db.Employees
                .Include(e => e.EmploymentDetails)
                .Include(e => e.EmergencyContacts)//
                .Include(e => e.Qualifications)
                .Include(e => e.Experiences)
                .Include(e => e.Relatives)
                .Include(e => e.BankDetails)//
                .Include(e => e.Documents)
                .Include(e => e.Vaccinations)
                .FirstOrDefaultAsync(x => x.Id == EmployeeId);
            if (emp == null)
            {
                return NotFound();
            }
            using var transaction = await _db.Database.BeginTransactionAsync();

            try
            {
                // 1️⃣ Mark old employee as Transferred
                emp.Status = "Transferred";
                emp.ModifiedDate = DateTime.Now;
                var result = await _numberSeriesCodeGeneratorService.GetNextCodeReadOnlyAsync(CompanyId, LocationId, "Employee", DateTime.Now);
                // 2️⃣ Create new employee (clone)
                var newEmployee = new Employee
                {
                    EmployeeCode = result.Code, // generate new if required
                    OldEmployeeCode = emp.EmployeeCode,

                    FirstName = emp.FirstName,
                    MiddleName = emp.MiddleName,
                    LastName = emp.LastName,
                    DateOfBirth = emp.DateOfBirth,
                    Gender = emp.Gender,
                    BloodGroup = emp.BloodGroup,
                    Nationality = emp.Nationality,
                    Religion = emp.Religion,
                    MaritalStatus = emp.MaritalStatus,
                    AnniversaryDate = emp.AnniversaryDate,
                    Height = emp.Height,
                    Weight = emp.Weight,
                    GovernmentIdType = emp.GovernmentIdType,
                    GovernmentIdNumber = emp.GovernmentIdNumber,
                    GovernmentIdDocumentPath = emp.GovernmentIdDocumentPath,

                    CurrentAddress = new Address
                    {
                        AddressLine = emp.CurrentAddress.AddressLine,
                        City = emp.CurrentAddress.City,
                        State = emp.CurrentAddress.State,
                        Country = emp.CurrentAddress.Country,
                        PinCode = emp.CurrentAddress.PinCode
                    },
                    PermanentAddress = new Address
                    {
                        AddressLine = emp.PermanentAddress.AddressLine,
                        City = emp.PermanentAddress.City,
                        State = emp.PermanentAddress.State,
                        Country = emp.PermanentAddress.Country,
                        PinCode = emp.PermanentAddress.PinCode
                    },

                    ContactNumber = emp.ContactNumber,
                    CountryCode = emp.CountryCode,
                    AlternateContactNumber = emp.AlternateContactNumber,
                    PersonalEmail = emp.PersonalEmail,
                    WorkEmail = emp.WorkEmail,

                    EmployeePhotoPath = emp.EmployeePhotoPath,

                    Status = "Active",
                    CreatedBy = emp.ModifiedBy,
                    CreatedDate = DateTime.Now,
                    ModifiedBy = emp.ModifiedBy,
                    ModifiedDate = DateTime.Now,

                    // 🔁 Clone employment details with updated params
                    EmploymentDetails = new EmploymentDetails
                    {
                        CompanyId = CompanyId,
                        LocationId = LocationId,
                        DepartmentId = DepartmentId,
                        DesignationId = DesignationId,
                        EmploymentType = emp.EmploymentDetails.EmploymentType,
                        EmployeeCategoryId = EmployeeCategoryId,
                        SalaryCategoryId = SalaryCategoryId,
                        GradeId = GradeId,
                        ReportingManagerId = ReportingManagerId,
                        HODId = HODId,
                        DateOfJoining = emp.EmploymentDetails.DateOfJoining,
                        ConfirmationDate = emp.EmploymentDetails.ConfirmationDate,
                        ProbationPeriod = emp.EmploymentDetails.ProbationPeriod,
                    },

                    EmergencyContacts = new EmployeeEmergencyContactDetails
                    {
                        ContactName = emp.EmergencyContacts.ContactName,
                        Relationship = emp.EmergencyContacts.Relationship,
                        CountryCode = emp.EmergencyContacts.CountryCode,
                        ContactNumber = emp.EmergencyContacts.ContactNumber,
                        AlternateContactNumber = emp.EmergencyContacts.AlternateContactNumber,
                        EmailAddress = emp.EmergencyContacts.EmailAddress
                    },

                    // 🔁 Clone child collections (NO IDs!)
                    Qualifications = emp.Qualifications?
                        .Select(q => new EmployeeQualifications
                        {
                            Name = q.Name,
                            Institute = q.Institute,
                            From = q.From,
                            To = q.To,
                            Grade = q.Grade,
                            CertificatePath = q.CertificatePath
                        }).ToList(),

                    Experiences = emp.Experiences?
                        .Select(ex => new EmployeeExperiences
                        {
                            CompanyName = ex.CompanyName,
                            Designation = ex.Designation,
                            From = ex.From,
                            To = ex.To,
                            TotalYears = ex.TotalYears,
                            CertificatePath = ex.CertificatePath
                        }).ToList(),

                    Relatives = emp.Relatives?
                        .Select(r => new EmployeeRelatives
                        {
                            Name = r.Name,
                            Relation = r.Relation,
                            Gender = r.Gender,
                            Age = r.Age,
                            ContactNumber = r.ContactNumber
                        }).ToList(),
                    BankDetails = new EmployeeBankDetails
                    {
                        BankName = emp.BankDetails.BankName,
                        AccountNumber = emp.BankDetails.AccountNumber,
                        BranchName = emp.BankDetails.BranchName,
                        BankCodeType = emp.BankDetails.BankCodeType,
                        BankCode = emp.BankDetails.BankCode,
                        ESICNumber = emp.BankDetails.ESICNumber,
                        UANNumber = emp.BankDetails.UANNumber,
                        PFNumber = emp.BankDetails.PFNumber
                    },
                    Documents = emp.Documents?
                        .Select(d => new EmployeeDocuments
                        {
                            DocumentName = d.DocumentName,
                            DocumentValue = d.DocumentValue,
                            ExpiryDate = d.ExpiryDate,
                            DocumentPath = d.DocumentPath
                        }).ToList(),

                    Vaccinations = emp.Vaccinations?
                        .Select(v => new EmployeeVaccinations
                        {
                            VaccineName = v.VaccineName,
                            DoseNumber = v.DoseNumber,
                            Date = v.Date,
                            CertificatePath = v.CertificatePath
                        }).ToList()
                };
                var seqResult = await _numberSeriesCodeGeneratorService.UpdateNumberSeriesSequenceAsync(result.NumberSeriesId, newEmployee.EmployeeCode);
                _db.Employees.Add(newEmployee);
                await _db.SaveChangesAsync();

                await transaction.CommitAsync();

                return Ok(new
                {
                    Message = "Employee transferred successfully",
                    OldEmployeeId = emp.Id,
                    OldEmployeeCode = emp.EmployeeCode,
                    NewEmployeeId = newEmployee.Id,
                    NewEmployeeCode = newEmployee.EmployeeCode
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        #endregion

        #region API Calls
        public async Task<IActionResult> GetDropDowns(int locationId)
        {
            var departments = await _dropdownService.GetDepartmentSelectList(locationId);
            var designations = await _dropdownService.GetDesignationSelectList(locationId, null, true);
            var employeeCategory = await _dropdownService.GetCategorySelectList(locationId, "Employee");
            var salaryCategory = await _dropdownService.GetCategorySelectList(locationId, "Salary");
            var grade = await _dropdownService.GetGradeSelectList(locationId);
            var empList = await _db.Employees.Where(x => x.EmploymentDetails.LocationId == locationId && x.Status == "Active")
                .Select(x => new { x.Id, text = x.EmployeeCode + " - " + x.GetFullName() })
                .ToListAsync();
            return Json(new { dept = departments, desg = designations, empCat = employeeCategory, salCat = salaryCategory, grade, empList });
        }
        //Datatable query
        [HttpPost]
        public async Task<IActionResult> GetEmployeesList()
        {
            try
            {
                // DataTables parameters
                int draw = Convert.ToInt32(Request.Form["draw"]);
                int start = Convert.ToInt32(Request.Form["start"]);
                int length = Convert.ToInt32(Request.Form["length"]);
                string searchValue = Request.Form["search[value]"];

                //Extract sorting information
                int sortColumnIndex = Convert.ToInt32(Request.Form["order[0][column]"]);
                string sortDirection = Request.Form["order[0][dir]"];

                int userId = int.Parse(HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value);
                List<int> locationAccess = await _dropdownService.GetAccessibleLocationIdsAsync(userId);

                var query = _db.Employees.Where(x => locationAccess.Contains(x.EmploymentDetails.LocationId) || x.EmploymentDetails == null)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Company)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Location)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Department)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Designation)
                    .Select(x => new
                    {
                        Id = x.Id,
                        EmployeeCode = x.EmployeeCode ?? "ETempCode",
                        Name = (x.FirstName + " " + (x.MiddleName ?? "") + " " + (x.LastName ?? "")).Trim(),
                        Department = x.EmploymentDetails.Department.DepartmentName ?? "",
                        Designation = x.EmploymentDetails.Designation.DesignationName ?? "",
                        Company = x.EmploymentDetails.Company.CompanyName ?? "",
                        Location = x.EmploymentDetails.Location.LocationName ?? "",
                        Status = x.Status
                    }).AsQueryable();

                // Search filter
                if (!string.IsNullOrEmpty(searchValue))
                {
                    query = query.Where(i =>
                        i.EmployeeCode.Contains(searchValue) ||
                        i.Name.Contains(searchValue) ||
                        i.Department.Contains(searchValue) ||
                        i.Designation.Contains(searchValue) ||
                        i.Company.Contains(searchValue) ||
                        i.Location.Contains(searchValue) ||
                        i.Status.Contains(searchValue)
                    );
                }
                // Sorting logic
                var columns = new List<string>
                {
                    "EmployeeCode",
                    "Name",
                    "Department",
                    "Designation",
                    "Company",
                    "Location",
                    "Status"
                };
                if (sortColumnIndex >= 0 && sortColumnIndex < columns.Count)
                {
                    string sortColumn = columns[sortColumnIndex];
                    string orderQuery = $"{sortColumn} {sortDirection}";
                    query = query.OrderBy(orderQuery);
                }

                int recordsTotal = _db.Employees.Count();

                int recordsFiltered = query.Count();
                var data = query.Skip(start).Take(length).ToList();

                return Ok(new
                {
                    draw = draw,
                    recordsTotal = recordsTotal,
                    recordsFiltered = recordsFiltered,
                    data = data
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        #endregion

        #region Helper Function
        public async Task LoadEmployeeViewData(int employeeId, string? currentCountry, string? currentState, string? permCountry, string? permState)
        {
            ViewBag.Nationality = await _dropdownService.GetNationalitySelectList();
            ViewBag.Country = await _dropdownService.GetCountrySelectList();
            ViewBag.CountryCode = await _dropdownService.GetCountryCodeSelectList();
            ViewBag.Gender = await _dropdownService.GetLookupSelectList("LKP0002");
            ViewBag.BloodGroup = await _dropdownService.GetLookupSelectList("LKP0006");
            ViewBag.MaritalStatus = await _dropdownService.GetLookupSelectList("LKP0005");
            ViewBag.GovernmentIdType = await _dropdownService.GetLookupSelectList("LKP0003");
            if (!string.IsNullOrWhiteSpace(currentCountry))
            {
                ViewBag.CurrentState = await _dropdownService.GetStateSelectList(currentCountry);
            }
            if (!string.IsNullOrWhiteSpace(currentState))
            {
                ViewBag.CurrentCity = await _dropdownService.GetCitySelectList(currentState);
            }
            if (!string.IsNullOrWhiteSpace(permCountry))
            {
                ViewBag.PermanentState = await _dropdownService.GetStateSelectList(permCountry);
            }
            if (!string.IsNullOrWhiteSpace(permState))
            {
                ViewBag.PermanentCity = await _dropdownService.GetCitySelectList(permState);
            }
        }
        private async Task LoadEmploymentViewData(int employeeId)
        {
            var employee = await _db.Employees.Include(e => e.EmploymentDetails).FirstOrDefaultAsync(e => e.Id == employeeId);
            ViewBag.Company = await _dropdownService.GetCompanySelectList();
            ViewBag.EmploymentType = await _dropdownService.GetLookupSelectList("LKP0001");
            if (employee.EmploymentDetails == null)
            {
                return;
            }
            ViewBag.Location = await _dropdownService.GetLocationSelectList(employee.EmploymentDetails.CompanyId);
            var locationId = employee.EmploymentDetails.LocationId;
            ViewBag.Department = await _dropdownService.GetDepartmentSelectList(locationId);
            ViewBag.Designation = await _dropdownService.GetDesignationSelectList(locationId, null, true);
            ViewBag.EmployeeCategory = await _dropdownService.GetCategorySelectList(locationId, "Employee");
            ViewBag.SalaryCategory = await _dropdownService.GetCategorySelectList(locationId, "Salary");
            ViewBag.Grade = await _dropdownService.GetGradeSelectList(locationId);
            var empList = await _db.Employees
                .Where(x => x.EmploymentDetails.LocationId == locationId && x.Status == "Active")
                .Select(x => new SelectListItem(x.EmployeeCode + " - " + x.GetFullName(), x.Id.ToString()))
                .ToListAsync();
            ViewBag.ReportingManager = empList;
            ViewBag.HOD = empList;
        }
        private async Task LoadEmergencyContactViewData(int employeeId)
        {
            ViewBag.CountryCode = await _dropdownService.GetCountryCodeSelectList();
            ViewBag.Relation = await _dropdownService.GetLookupSelectList("LKP0010");
        }
        private async Task LoadQualificationViewData(int employeeId)
        {
            var employee = await _db.Employees.Include(e => e.Qualifications).FirstOrDefaultAsync(e => e.Id == employeeId);
            ViewBag.EmployeeId = employee.Id;
            ViewBag.Data = employee.Qualifications;
        }
        private async Task LoadExperienceViewData(int employeeId)
        {
            var employee = await _db.Employees.Include(e => e.Experiences).FirstOrDefaultAsync(e => e.Id == employeeId);
            ViewBag.EmployeeId = employee?.Id;
            ViewBag.Data = employee?.Experiences;
        }
        private async Task LoadRelativeViewData(int employeeId)
        {
            var employee = await _db.Employees.Include(e => e.Relatives).FirstOrDefaultAsync(e => e.Id == employeeId);
            ViewBag.EmployeeId = employee?.Id;
            ViewBag.Data = employee?.Relatives;
            ViewBag.Gender = await _dropdownService.GetLookupSelectList("LKP0002");
            ViewBag.Relation = await _dropdownService.GetLookupSelectList("LKP0010");
        }
        private async Task LoadBankViewData()
        {
            ViewBag.BankCode = await _dropdownService.GetLookupSelectList("LKP0011");
        }
        private async Task LoadDocumentViewData(int employeeId)
        {
            var employee = await _db.Employees.Include(e => e.Documents).FirstOrDefaultAsync(e => e.Id == employeeId);
            ViewBag.EmployeeId = employee?.Id;
            ViewBag.Data = employee?.Documents;
            ViewBag.DocumentName = await _dropdownService.GetLookupSelectList("LKP0003");
        }
        private async Task LoadVaccinationViewData(int employeeId)
        {
            var employee = await _db.Employees.Include(e => e.Vaccinations).FirstOrDefaultAsync(e => e.Id == employeeId);
            ViewBag.EmployeeId = employee?.Id;
            ViewBag.Data = employee?.Vaccinations;
        }
        #endregion
    }
}
