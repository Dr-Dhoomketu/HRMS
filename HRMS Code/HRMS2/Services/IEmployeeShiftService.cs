using System.Threading.Tasks;

namespace HRMS2.Services
{
    public interface IEmployeeShiftService
    {
        Task SyncEmployeeShiftAsync(int month, int year);
        Task SyncShiftToClientAsync(string empCode, DateTime shiftDate);
    
}
}
