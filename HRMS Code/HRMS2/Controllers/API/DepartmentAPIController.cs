
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using HRMS2.Data;
using HRMS2.Models;
namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DepartmentAPIController : ControllerBase
    {
        private readonly HRMSDbContext _context;

        public DepartmentAPIController(HRMSDbContext context)
        {
            _context = context;
        }

        // ✅ GET ALL DEPARTMENTS
        [HttpGet("get-all")]
        public async Task<IActionResult> GetAll()
        {
            var data = await _context.DepartmentMasters
                .Include(d => d.Ref_CompanyId)
                .Include(d => d.Ref_LocationId)
                .Where(d => d.IsActive)
                .Select(d => new
                {
                    d.DepartmentId,
                    d.DepartmentCode,
                    d.DepartmentName,
                    d.Ref_CompanyId,
                    CompanyName = d.Company.CompanyName,
                    d.Ref_LocationId,
                    LocationName = d.Location.LocationName,
                    d.Description,
                    d.IsActive
                })
                .ToListAsync();

            return Ok(data);
        }

        // ✅ GET BY ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _context.DepartmentMasters
                .Include(d => d.Ref_CompanyId)
                .Include(d => d.Ref_LocationId)
                .Where(d => d.DepartmentId == id)
                .Select(d => new
                {
                    d.DepartmentId,
                    d.DepartmentCode,
                    d.DepartmentName,
                    d.Ref_CompanyId,
                    CompanyName = d.Company.CompanyName,
                    d.Ref_LocationId,
                    LocationName = d.Location.LocationName,
                    d.Description,
                    d.FromDate,
                    d.ToDate,
                    d.IsActive
                })
                .FirstOrDefaultAsync();

            if (data == null)
                return NotFound("Department not found");

            return Ok(data);
        }
    }
}