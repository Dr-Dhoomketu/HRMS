using HRMS2.Data;
using HRMS2.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Services
{
    public class EmployeeShiftService : IEmployeeShiftService
    {
        private readonly HRMSDbContext _hrms;
        private readonly ClientDbContext _client;

        public EmployeeShiftService(HRMSDbContext hrms, ClientDbContext client)
        {
            _hrms = hrms;
            _client = client;
        }

        public async Task SyncEmployeeShiftAsync(int month, int year)
        {
            var attendanceList = await _client.A_EmployeeAttendance_AGRO
                .Where(a =>
                    a.dateoffice.Month == month &&
                    a.dateoffice.Year == year &&
                    a.presentvalue == 1
                )
                .ToListAsync();

            foreach (var att in attendanceList)
            {
                string empCode = att.paycode;
                int empId = _hrms.Employees.Where(e => e.EmployeeCode.Trim() == empCode.Trim()).Select(e => e.Id).FirstOrDefault();
                DateTime shiftDate = att.dateoffice.Date;

                // 1️⃣ ACTIVE EMPLOYEE
                var employee = await _hrms.Employees
                    .Where(e => e.EmployeeCode.Trim() == empCode.Trim() && e.Status == "Active")
                    .Select(e => new
                    {
                        e.EmploymentDetails.CompanyId,
                        e.EmploymentDetails.LocationId
                    })
                    .FirstOrDefaultAsync();

                if (employee == null)
                    continue;

                // 2️⃣ ACTIVE SHIFT (MATCH BY NAME)
                var shiftId = await _hrms.ShiftMasters
                    .Where(s =>
                        s.ShiftName == att.shift &&
                        s.IsActive == true
                    )
                    .Select(s => s.ShiftId)
                    .FirstOrDefaultAsync();

                if (shiftId == 0)
                    continue;

                // 3️⃣ CHECK EXISTING
                var existing = await _hrms.EmployeeShifts.FirstOrDefaultAsync(es => es.EmployeeId == empId && es.ShiftDate == shiftDate);

                if (existing == null)
                {
                    _hrms.EmployeeShifts.Add(new EmployeeShift
                    {
                        EmployeeId = empId,
                        ShiftDate = shiftDate,
                        ShiftId = shiftId,
                        CompanyId = employee.CompanyId,
                        LocationId = employee.LocationId,
                        CreatedDate = DateTime.Now
                    });
                }
                else if (existing.ShiftId != shiftId)
                {
                    existing.ShiftId = shiftId;
                    existing.CompanyId = employee.CompanyId;
                    existing.LocationId = employee.LocationId;
                }
            }

            await _hrms.SaveChangesAsync();
        }


        public async Task SyncShiftToClientAsync(string empCode, DateTime shiftDate)
        {
            // 1️⃣ Get shiftId from HRMS
            var empShift = await _hrms.EmployeeShifts
                .Where(x =>
                    x.Employee.EmployeeCode == empCode &&
                    x.ShiftDate.Date == shiftDate.Date)
                .Select(x => new { x.ShiftId })
                .FirstOrDefaultAsync();

            if (empShift == null)
                return;

            // 2️⃣ Get shift name
            string shiftName = await _hrms.ShiftMasters
                .Where(s => s.ShiftId == empShift.ShiftId && s.IsActive)
                .Select(s => s.ShiftName)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(shiftName))
                return;

            // 3️⃣ Update CLIENT DB safely by DATE RANGE
            await _client.Database.ExecuteSqlRawAsync(@"
            UPDATE webtos.dbo.A_EmployeeAttendance_AGRO
            SET shift = @shiftName
            WHERE paycode = @empCode
              AND dateoffice >= @date
              AND dateoffice < DATEADD(DAY,1,@date)
        ",
            new SqlParameter("@shiftName", shiftName.Trim()),
            new SqlParameter("@empCode", empCode.Trim()),
            new SqlParameter("@date", shiftDate.Date));
        }
    }

}

