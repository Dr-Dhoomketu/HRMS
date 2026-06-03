using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Hosting;

namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmployeesApiController : ControllerBase
    {
        private readonly HRMSDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        public EmployeesApiController(HRMSDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }
        [HttpGet("ActiveEmployees")]
        public async Task<IActionResult> GetActiveEmployees()
        {
            try
            {
                var employees = await _context.Employees
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Company)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Location)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Department)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Designation)
                    .Where(e => e.Status == "Active")
                    .Select(e => new
                    {
                        e.Id,
                        e.EmployeeCode,
                        EmployeeName = e.FirstName + " " + e.LastName,

                        Department = e.EmploymentDetails.Department.DepartmentName,
                        Designation = e.EmploymentDetails.Designation.DesignationName,
                        Company = e.EmploymentDetails.Company.CompanyName,
                        Location = e.EmploymentDetails.Location.LocationName,

                        e.ContactNumber,
                        e.PersonalEmail,
                        e.Status,
                        e.EmployeePhotoPath
                    })
                    .ToListAsync();

                return Ok(new
                {
                    Status = true,
                    Message = "Active employee list fetched successfully",
                    Count = employees.Count,
                    Data = employees
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Status = false,
                    Message = ex.Message
                });
            }
        }
        [HttpGet("EmployeesWithCode")]
        public async Task<IActionResult> GetEmployeesWithCode(string employeeCode)
        {
            try
            {
                var query = _context.Employees
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Department)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Designation)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Company)
                    .Include(e => e.EmploymentDetails)
                        .ThenInclude(ed => ed.Location)
                    .Where(e => e.Status == "Active");

                if (!string.IsNullOrEmpty(employeeCode))
                {
                    query = query.Where(e => e.EmployeeCode == employeeCode);
                }

                var employees = await query
                    .Select(e => new
                    {
                        e.Id,
                        e.EmployeeCode,

                        EmployeeName = (e.FirstName ?? "") + " " + (e.LastName ?? ""),

                        Department = e.EmploymentDetails != null
                            ? e.EmploymentDetails.Department.DepartmentName
                            : null,

                        Designation = e.EmploymentDetails != null
                            ? e.EmploymentDetails.Designation.DesignationName
                            : null,

                        CompanyId = e.EmploymentDetails != null
                            ? e.EmploymentDetails.Company.CompanyId
                            : (int?)null,

                        CompanyName = e.EmploymentDetails != null
                            ? e.EmploymentDetails.Company.CompanyName
                            : null,

                        LocationId = e.EmploymentDetails != null
                            ? e.EmploymentDetails.Location.LocationId
                            : (int?)null,

                        LocationName = e.EmploymentDetails != null
                            ? e.EmploymentDetails.Location.LocationName
                            : null,

                        e.ContactNumber,
                        e.PersonalEmail,
                        e.Status,
                        e.EmployeePhotoPath
                    })
                    .OrderBy(e => e.EmployeeCode)
                    .ToListAsync();

                return Ok(new
                {
                    Status = true,
                    Message = "Employee list fetched successfully",
                    Count = employees.Count,
                    Data = employees
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Status = false,
                    Message = ex.Message
                });
            }
        }
        [HttpGet("api/company")]
        public async Task<IActionResult> GetCompanies()
        {
            var companies = await _context.CompanyMasters
                .Where(c => c.IsActive)
                .Select(c => new
                {
                    c.CompanyId,
                    c.CompanyCode,
                    c.CompanyName,
                    c.Ref_CorporateId,
                    c.FromDate,
                    c.ToDate,
                    c.LogoPath
                })
                .OrderBy(c => c.CompanyCode)
                .ToListAsync();

            return Ok(companies);
        }

        [HttpPost("UploadFaceId")]
        public async Task<IActionResult> UploadFaceId(int employeeId, IFormFile FaceIdFile)
        {
            try
            {
                if (FaceIdFile == null || FaceIdFile.Length == 0)
                    return BadRequest("No file uploaded");

                var employee = await _context.Employees.FindAsync(employeeId);

                if (employee == null)
                    return NotFound("Employee not found");

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                var ext = Path.GetExtension(FaceIdFile.FileName).ToLower();

                if (!allowedExtensions.Contains(ext))
                    return BadRequest("Only jpg, jpeg, png allowed");

                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "Employee", "FaceId");

                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                string fileName = Guid.NewGuid() + ext;
                string fullPath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await FaceIdFile.CopyToAsync(stream);
                }

                string relativePath = Path.Combine("Employee", "FaceId", fileName).Replace("\\", "/");


                employee.EmployeePhotoPath = relativePath;

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    path = relativePath
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        [HttpPost("SaveFaceData")]
        public async Task<IActionResult> SaveFaceData([FromBody] FaceDataRequest request)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(new
                    {
                        Status = false,
                        Message = "Invalid request"
                    });
                }

                if (request.FaceData == null || !request.FaceData.Any())
                {
                    return BadRequest(new
                    {
                        Status = false,
                        Message = "Face data required"
                    });
                }

                var employee = await _context.Employees
                    .FirstOrDefaultAsync(x => x.Id == request.EmployeeId);

                if (employee == null)
                {
                    return NotFound(new
                    {
                        Status = false,
                        Message = "Employee not found"
                    });
                }

                string faceDataJson = System.Text.Json.JsonSerializer.Serialize(request.FaceData);

                var faceEntity = new EmployeeFaceData
                {
                    EmployeeId = request.EmployeeId,
                    FaceData = faceDataJson,
                    CreatedDate = DateTime.Now
                };

                _context.EmployeeFaceData.Add(faceEntity);

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    Status = true,
                    Message = "Face data saved successfully",
                    Data = faceEntity
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Status = false,
                    Message = ex.Message
                });
            }
        }

        [HttpGet("GetFaceData")]
        public async Task<IActionResult> GetFaceData(int employeeId)
        {
            try
            {
                var employee = await _context.Employees
                    .FirstOrDefaultAsync(x => x.Id == employeeId);

                if (employee == null)
                {
                    return NotFound(new
                    {
                        Status = false,
                        Message = "Employee not found"
                    });
                }

                var faceData = await _context.EmployeeFaceData
                    .Where(x => x.EmployeeId == employeeId)
                    .OrderByDescending(x => x.Id)
                    .FirstOrDefaultAsync();

                if (faceData == null)
                {
                    return NotFound(new
                    {
                        Status = false,
                        Message = "Face data not found"
                    });
                }

                var data = System.Text.Json.JsonSerializer
                    .Deserialize<List<float>>(faceData.FaceData);

                return Ok(new
                {
                    Status = true,
                    Message = "Face data fetched successfully",
                    Data = new
                    {
                        faceData.Id,
                        faceData.EmployeeId,
                        FaceData = data,
                        faceData.CreatedDate
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Status = false,
                    Message = ex.Message
                });
            }
        }
    }
}