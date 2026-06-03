
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using HRMS2.Data;
using HRMS2.Models;
namespace HRMS2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LocationApiController : ControllerBase
    {
        private readonly HRMSDbContext  _context;

        public LocationApiController(HRMSDbContext context)
        {
            _context = context;
        }

        // GET: api/locationapi/active
        [HttpGet("active")]
        public async Task<IActionResult> GetActiveLocations()
        {
            var locations = await _context.LocationMasters
                .Where(l => l.IsActive)
                .Select(l => new
                {
                    l.LocationId,
                    l.LocationCode,
                    l.LocationName,
                    CompanyId = l.Ref_CompanyId,
                    CorporateId = l.Ref_CorporateId
                })
                .OrderBy(l => l.LocationName)
                .ToListAsync();

            return Ok(locations);
        }
    }
}