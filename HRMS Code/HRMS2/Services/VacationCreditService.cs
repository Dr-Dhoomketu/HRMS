//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.EntityFrameworkCore;

//public class VacationCreditService
//{
//    private readonly HRMSDbContext _db;
//    public VacationCreditService(HRMSDbContext db) => _db = db;

//    //GET SETTLEMENT DATE WHERE CYCLE SHOULD RESTART
//    private async Task<DateTime?> GetSettlementCycleStart(string empCode)
//    {
//        return await _db.VacationSettlementModel
//        .Where(s => s.EmpCode == empCode
//                    && s.IsLeaveCycleStart == true
//                    && s.ApprovalStatus == "Approved"
//                    && s.ActualDueDate != null)
//        .OrderByDescending(s => s.ActualDueDate)
//        .Select(s => s.ActualDueDate)
//        .FirstOrDefaultAsync();
//    }

//    public async Task ProcessVacationCredit(string empCode)
//    {
//        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeCode == empCode);
//        if (emp == null) return;

//        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

//        // 1️⃣ Get Vacation Policy
//        var policy = await _db.LeaveMasters.FirstOrDefaultAsync(x =>
//            x.Ref_CompanyId == emp.EmploymentDetails.CompanyId &&
//            x.Ref_LocationId == emp.EmploymentDetails.LocationId &&
//            x.Ref_CategoryId == emp.EmploymentDetails.EmployeeCategoryId &&
//            x.IsActive);

//        if (policy == null || policy.LeaveName == null) return;

//        var lookup = await _db.LookupDetails
//            .FirstOrDefaultAsync(x => x.Id == policy.LeaveName && x.Status);

//        if (lookup == null || !lookup.DetailName.ToLower().Contains("vacation"))
//            return;

//        decimal credit = policy.LeaveCount;
//        int cycleMonths = (int)(policy.CycleInYears * 12);

//        // 2️⃣ Get Leave Balance
//        var balance = await _db.LeaveBalanceDetails
//            .FirstOrDefaultAsync(x => x.EmpCode == empCode && x.LeaveDetailId == policy.LeaveName);

//        if (balance == null)
//        {
//            balance = new LeaveBalanceDetail
//            {
//                EmpCode = empCode,
//                EmpName = $"{emp.FirstName} {emp.LastName}",
//                LeaveDetailId = policy.LeaveName.Value,
//                LeaveCount = 0,
//                LastCreditDate = null
//            };

//            _db.LeaveBalanceDetails.Add(balance);
//            await _db.SaveChangesAsync();
//        }

//        //CHECK VACATION SETTLEMENT CYCLE RESET
//        DateTime? settlementCycleStart = await GetSettlementCycleStart(empCode);

//        if (settlementCycleStart != null)
//        {
//            if (balance.LastCreditDate == null || settlementCycleStart > balance.LastCreditDate)
//            {
//                balance.LastCreditDate = settlementCycleStart;
//                await _db.SaveChangesAsync();
//            }

//            // ⭐ NEW LOGIC: SUBTRACT LEAVE DAYS FROM BALANCE
//            var settlement = await _db.VacationSettlementModel
//                .Where(s => s.EmpCode == empCode
//                            && s.IsLeaveCycleStart == true
//                            && s.ActualDueDate == settlementCycleStart)
//                .OrderByDescending(s => s.ActualDueDate)
//                .FirstOrDefaultAsync();

//            if (settlement != null)
//            {
//                decimal used = settlement.Leavedays.GetValueOrDefault();

//                balance.LeaveCount -= used;

//                if (balance.LeaveCount < 0)
//                    balance.LeaveCount = 0;

//                await _db.SaveChangesAsync();
//            }
//        }

//        // FIRST CYCLE CREDIT (At DOJ + CycleMonths)
//        if (balance.LastCreditDate == null)
//        {
//            DateOnly firstCycleStart = emp.EmploymentDetails.DateOfJoining.Value;
//            DateOnly firstCycleEnd = firstCycleStart.AddMonths(cycleMonths);

//            if (today < firstCycleEnd)
//                return;

//            balance.LeaveCount = credit;
//            balance.LastCreditDate = firstCycleEnd.ToDateTime(new TimeOnly(0, 0));

//            await _db.SaveChangesAsync();
//            return;
//        }


//        // -------------------------------------------------------
//        // ⭐⭐ FIXED REJOIN + CYCLE LOGIC SECTION ⭐⭐
//        // -------------------------------------------------------

//        // Start from last credit date
//        DateOnly cycleStart = DateOnly.FromDateTime(balance.LastCreditDate.Value);

//        // Check REJOIN logic
//        var rejoin = await _db.VacationRejoin
//            .Where(x => x.EmpCode == empCode)
//            .OrderByDescending(x => x.RejoinDate)
//            .FirstOrDefaultAsync();

//        if (rejoin != null && DateOnly.FromDateTime(rejoin.RejoinDate) > cycleStart)
//        {
//            // Reset cycle start to rejoin date
//            cycleStart = DateOnly.FromDateTime(rejoin.RejoinDate);
//            balance.LastCreditDate = rejoin.RejoinDate;
//            await _db.SaveChangesAsync();
//        }

//        // Calculate next cycle end
//        DateOnly cycleEnd = cycleStart.AddMonths(cycleMonths);

//        // If cycle not completed → no credit
//        if (today < cycleEnd)
//            return;

//        // Credit leave now
//        if (policy.CarryForward)
//            balance.LeaveCount += credit;
//        else
//            balance.LeaveCount = credit;

//        balance.LastCreditDate = cycleEnd.ToDateTime(new TimeOnly(0, 0));

//        await _db.SaveChangesAsync();


//    }



//    //CREDIT EVERY EMPLOYEE
//    public async Task RunForAllEmployees()
//    {
//        var codes = await _db.Employees.Where(e => e.EmploymentDetails.DateOfJoining != null && e.Status == "Active").Select(e => e.EmployeeCode).ToListAsync();
//        foreach (var code in codes) await ProcessVacationCredit(code);
//    }
//}
