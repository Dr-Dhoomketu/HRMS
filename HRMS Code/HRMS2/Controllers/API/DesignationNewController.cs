
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRMS2.Data;
using HRMS2.Models;
namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DesignationNewController : ControllerBase
    {
        private readonly HRMSDbContext _context;

        public DesignationNewController(HRMSDbContext context)
        {
            _context = context; 
        }

        // ✅ GET ALL DESIGNATIONS
        [HttpGet("get-all")]
        public async Task<IActionResult> GetAll()
        {
            var data = await _context.DesignationMasters
                .Where(x => x.IsActive)
                .Select(x => new
                {
                    x.DesigId,
                    x.DesignationCode,
                    x.DesignationName,
                    x.Ref_CompanyId,
                    x.Ref_LocationId,
                    x.Level,
                    x.IsActive
                })
                .ToListAsync();

            return Ok(data);
        }

        // ✅ GET BY ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _context.DesignationMasters
                .Where(x => x.DesigId == id)
                .Select(x => new
                {
                    x.DesigId,
                    x.DesignationCode,
                    x.DesignationName,
                    x.Ref_CompanyId,
                    x.Ref_LocationId,
                    x.Level,
                    x.Description,
                    x.FromDate,
                    x.ToDate,
                    x.IsActive
                })
                .FirstOrDefaultAsync();

            if (data == null)
                return NotFound("Designation not found");

            return Ok(data);
        }


    }
}