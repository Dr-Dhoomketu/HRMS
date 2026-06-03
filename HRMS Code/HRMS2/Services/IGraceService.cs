using HRMS2.Models;

namespace HRMS2.Services
{
    public interface IGraceService
    {
        public Task<int> DeductLeave(LateComingPolicy policy, int totalLateMinutes, int employeeId);
        public Task<int> DeductAttendance(LateComingPolicy policy, int totalLateMinutes, int employeeId, DateTime attendanceDate);
        public Task EvaluateGraceInTime(string empCode, DateOnly attDate, Attendance? attendance);
        public Task EvaluateGraceOutTime(string empCode, DateOnly attDate, Attendance? attendance);
        public Task EvaluateGraceGatePass(int employeeId, TimeOnly startTime, TimeOnly endTime);
        public Task RunAllPolicies();
        public Task UpdateGraceByType(string policyType);
        public Task UpdateGrace(LateComingPolicy policy);
        public Task UpdateEmployeeGrace(int EmployeeId);
    }
}
