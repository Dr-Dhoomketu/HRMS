using HRMS2.Services;
using HRMS2.Data;
using Microsoft.EntityFrameworkCore;

public class ExpiryBackgroundJob
{
    private readonly CommonExpiryService _expiryService;
    private readonly HRMSDbContext _db;

    public ExpiryBackgroundJob(CommonExpiryService expiryService, HRMSDbContext db)
    {
        _expiryService = expiryService;
        _db = db;
    }

    public async Task RunExpiry()
    {
        var today = DateTime.Today;

        
        await _expiryService.AutoDeactivateAsync(
            _db.GradeMasters
                .Where(x => x.IsActive
                         && x.ToDate != null
                         && x.ToDate <= today),
            x =>
            {
                x.IsActive = false;
                x.ModifiedDate = DateTime.Now;
                x.ModifiedBy = 1;
            }
        );

        
        await _expiryService.AutoDeactivateAsync(
            _db.DesignationMasters
                .Where(x => x.IsActive
                         && x.ToDate != null
                         && x.ToDate <= today),
            x =>
            {
                x.IsActive = false;
                x.ModifiedDate = DateTime.Now;
                x.ModifiedBy = 1;
            }
        );
        await _expiryService.AutoDeactivateAsync(
           _db.DocumentMasters
               .Where(x => x.IsActive
                        && x.ToDate != null
                        && x.ToDate <= today),
           x =>
           {
               x.IsActive = false;
               x.ModifiedDate = DateTime.Now;
               x.ModifiedBy = 1;
           }
       );

    }
}
