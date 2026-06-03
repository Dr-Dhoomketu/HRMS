using System;
using System.Threading.Tasks;

namespace HRMS2.Services
{
    public interface IShiftSyncService
    {
        Task SyncShiftToClientAsync(string empCode, DateTime shiftDate);
    }
}
