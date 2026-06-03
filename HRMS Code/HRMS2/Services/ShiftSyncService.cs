using HRMS2.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Services
{
    public class ShiftSyncService : IShiftSyncService
    {
        private readonly HRMSDbContext _hrms;
        private readonly ClientDbContext _client;

        public ShiftSyncService(HRMSDbContext hrms, ClientDbContext client)
        {
            _hrms = hrms;
            _client = client;
        }

        public async Task SyncShiftToClientAsync(string empCode, DateTime shiftDate)
        {
            var empShift = await _hrms.EmployeeShifts
                .Where(x =>
                    x.Employee.EmployeeCode == empCode &&
                    x.ShiftDate.Date == shiftDate.Date)
                .Select(x => x.ShiftId)
                .FirstOrDefaultAsync();

            if (empShift == 0)
                return;

            string shiftName = await _hrms.ShiftMasters
                .Where(s => s.ShiftId == empShift && s.IsActive)
                .Select(s => s.ShiftName)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(shiftName))
                return;

            await _client.Database.ExecuteSqlRawAsync(@"
                UPDATE webtos.dbo.A_EmployeeAttendance_AGRO
                SET shift = @shiftName
                WHERE paycode = @empCode
                  AND dateoffice >= @date
                  AND dateoffice < DATEADD(DAY,1,@date)",
                new SqlParameter("@shiftName", shiftName.Trim()),
                new SqlParameter("@empCode", empCode.Trim()),
                new SqlParameter("@date", shiftDate.Date)
            );
        }
    }
}
