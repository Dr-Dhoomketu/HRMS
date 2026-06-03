using HRMS2.Data;
using Microsoft.EntityFrameworkCore;

public class CommonExpiryService
{
    private readonly HRMSDbContext _db;

    public CommonExpiryService(HRMSDbContext db)
    {
        _db = db;
    }

   
    public async Task AutoDeactivateAsync<TEntity>(
        IQueryable<TEntity> source,
        Action<TEntity> deactivateAction
    ) where TEntity : class
    {
        var list = await source.ToListAsync();

        foreach (var item in list)
        {
            deactivateAction(item);
        }

        await _db.SaveChangesAsync();
    }
}
