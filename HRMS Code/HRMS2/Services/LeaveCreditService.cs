//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.EntityFrameworkCore;

//public class LeaveCreditService
//{
//    private readonly HRMSDbContext _db;
//    public LeaveCreditService(HRMSDbContext db) => _db = db;

//    public async Task AutoCreditLeaves()
//    {
//        DateTime today = DateTime.Today;

//        // 🔹 Financial Year (MANDATORY CalendarYearStart & CalendarYearEnd)
//        var fy = await _db.FinancialYearMasters.Where(f => f.IsActive)
//            .OrderByDescending(f => f.FinId)
//            .FirstOrDefaultAsync();

//        if (fy == null || fy.CalendarYearStart == null || fy.CalendarYearEnd == null)
//            return; // ❌ cannot credit without calendar year defined

//        DateTime cyStart = fy.CalendarYearStart.Value;
//        DateTime cyEnd = fy.CalendarYearEnd.Value;

//        var employees = await _db.Employees.ToListAsync();
//        var policies = await _db.LeaveMasters.Where(x => x.IsActive).ToListAsync();

//        foreach (var emp in employees)
//        {
//            if (emp.DOJ == null) continue;

//            foreach (var policy in policies)
//            {
//                // Match Company + Location + Category
//                if (policy.Ref_CompanyId != emp.Ref_CompanyId ||
//                    policy.Ref_LocationId != emp.Ref_LocationId ||
//                    policy.Ref_CategoryId.ToString() != emp.EmployeeCategory)
//                    continue;

//                // Manual cycle → no auto credit
//                if (policy.LeaveCycle?.ToLower() == "manual") continue;

//                bool shouldCredit = false;
//                decimal creditAmount = policy.LeaveCount;

//                // Fetch existing balance first
//                var balance = await _db.LeaveBalanceDetails
//                    .FirstOrDefaultAsync(x => x.EmpCode == emp.EmployeeCode &&
//                                              x.LeaveDetailId == policy.LeaveName);

//                // No credit before DOJ
//                if (emp.DOJ.Value.Date > today.Date) continue;

//                // 🟢 During probation
//                if (emp.ProbationPeriodDays > 0 && policy.AdvanceLeavesProbation.HasValue)
//                {
//                    DateTime probationEnd = emp.DOJ.Value.AddDays(emp.ProbationPeriodDays.Value);
//                    if (today <= probationEnd)
//                    {
//                        creditAmount = policy.AdvanceLeavesProbation.Value;
//                        shouldCredit = true;
//                    }
//                }

//                // 🔥 After probation
//                if (!shouldCredit)
//                {
//                    // Monthly
//                    if (policy.LeaveCycle == "Monthly" && today.Day == 1)
//                        shouldCredit = true;

//                    // Quarterly
//                    else if (policy.LeaveCycle == "Quarterly" &&
//                             new[] { 1, 4, 7, 10 }.Contains(today.Month) && today.Day == 1)
//                        shouldCredit = true;

//                    // Yearly (runs only on CalendarYearStart)
//                    else if (policy.LeaveCycle == "Yearly" && today.Date == cyStart.Date)
//                        shouldCredit = true;

//                    // DOJ 
//                    else if (policy.LeaveCycle == "DOJ" && today.Day == emp.DOJ.Value.Day)
//                        shouldCredit = true;
//                }

//                if (!shouldCredit) continue;

//                // Create balance if missing
//                if (balance == null)
//                {
//                    balance = new LeaveBalanceDetail
//                    {
//                        EmpCode = emp.EmployeeCode,
//                        EmpName = $"{emp.FirstName} {emp.LastName}",
//                        LeaveDetailId = policy.LeaveName.Value,
//                        LeaveCount = 0
//                    };
//                    _db.LeaveBalanceDetails.Add(balance);
//                }

//                // 🔥 Start of New Calendar Year → Carry forward logic
//                if (today.Date == cyStart.Date)
//                {
//                    if (!policy.CarryForward)
//                    {
//                        // No carry forward → reset
//                        balance.LeaveCount = 0;
//                    }
//                    else if (policy.CarryForward && policy.LeaveAccumulationLimit.HasValue)
//                    {
//                        // Carry forward with maximum accumulation
//                        if (balance.LeaveCount > policy.LeaveAccumulationLimit.Value)
//                            balance.LeaveCount = policy.LeaveAccumulationLimit.Value;
//                    }
//                }

//                // 🔥 CREDIT leave
//                balance.LeaveCount += creditAmount;

//                // 🔥 Accumulation Limit
//                if (policy.LeaveAccumulationLimit.HasValue &&
//                    balance.LeaveCount > policy.LeaveAccumulationLimit.Value)
//                {
//                    balance.LeaveCount = policy.LeaveAccumulationLimit.Value;
//                }

//                // 🔥 Lapse Days
//                if (policy.LapseDays.HasValue)
//                {
//                    DateTime lapseDate = cyStart.AddDays(Convert.ToDouble(policy.LapseDays.Value));
//                    if (today >= lapseDate)
//                        balance.LeaveCount = 0;
//                }

//                // 🔥 No negative
//                if (!policy.NegativeBalanceAllow && balance.LeaveCount < 0)
//                    balance.LeaveCount = 0;

//                await _db.SaveChangesAsync();
//            }
//        }
//    }
//}

using HRMS2.Data;
using HRMS2.Models;
using Microsoft.EntityFrameworkCore;

public class LeaveCreditService
{
    private readonly HRMSDbContext _db;
    public LeaveCreditService(HRMSDbContext db) => _db = db;

    public async Task AutoCreditLeaves()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        var fy = await _db.FinancialYearMasters
            .Where(f => f.IsActive)
            .OrderByDescending(f => f.FinId)
            .FirstOrDefaultAsync();

        if (fy == null || fy.CalendarYearStart == null || fy.CalendarYearEnd == null)
            return;

        DateTime cyStart = fy.CalendarYearStart.Value;
        DateTime cyEnd = fy.CalendarYearEnd.Value;

        var employees = await _db.Employees.ToListAsync();
        var policies = await _db.LeaveMasters.Where(x => x.IsActive).ToListAsync();

        foreach (var emp in employees)
        {
            if (emp.EmploymentDetails.DateOfJoining == null) continue;

            //Stop leave credit after resignation
            if (emp.EmploymentDetails.ResignationDate.HasValue &&
                emp.EmploymentDetails.ResignationDate.Value <= today)
                continue;

            //Stop leave credit after separation
            if (emp.EmploymentDetails.LastWorkingDate.HasValue &&
     emp.EmploymentDetails.LastWorkingDate.Value <= today)
                continue;


            if (emp.EmploymentDetails.DateOfJoining > today)
                continue;

            foreach (var policy in policies)
            {
                if (policy.Ref_CompanyId != emp.EmploymentDetails.CompanyId ||
                    policy.Ref_LocationId != emp.EmploymentDetails.LocationId ||
                    policy.Ref_CategoryId != emp.EmploymentDetails.EmployeeCategoryId)
                    continue;

                if (policy.LeaveCycle?.ToLower() == "manual") continue;

                bool shouldCredit = false;
                decimal creditAmount = 0m;

                var balance = await _db.LeaveBalanceDetails
                    .FirstOrDefaultAsync(x => x.EmployeeId == emp.Id &&
                                              x.LeaveDetailId == policy.LeaveName);

                if (balance == null)
                {
                    balance = new LeaveBalanceDetail
                    {
                        EmployeeId = emp.Id,
                        EmpName = $"{emp.FirstName} {emp.LastName}",
                        LeaveDetailId = policy.LeaveName.Value,
                        LeaveCount = 0,
                        LastCreditDate = null
                    };
                    _db.LeaveBalanceDetails.Add(balance);
                }

                bool hasProbation = emp.EmploymentDetails.ProbationPeriod.HasValue && emp.EmploymentDetails.ProbationPeriod.Value > 0;
                DateOnly probationEnd = hasProbation
                    ? emp.EmploymentDetails.DateOfJoining.Value.AddDays(emp.EmploymentDetails.ProbationPeriod.Value)
                    : emp.EmploymentDetails.DateOfJoining.Value;

                if (!hasProbation && emp.EmploymentDetails.ConfirmationDate.HasValue)
                {
                    probationEnd = emp.EmploymentDetails.ConfirmationDate.Value;
                    hasProbation = true;
                }

                bool inProbation = hasProbation && today < probationEnd;
                bool isProbationEndDay = hasProbation && today == probationEnd;
                int dojDay = emp.EmploymentDetails.DateOfJoining.Value.Day;
                string cycle = policy.LeaveCycle;

                if (inProbation && policy.AdvanceLeavesProbation.HasValue && today.Day == dojDay)
                {
                    creditAmount = policy.AdvanceLeavesProbation.Value;
                    shouldCredit = true;
                }

                if (isProbationEndDay && policy.AdvanceLeavesProbation.HasValue)
                {
                    balance.LeaveCount = 0; 
                    creditAmount = policy.LeaveCount;
                    shouldCredit = true;
                }

                if (!isProbationEndDay &&
                    shouldCredit == false &&
                    balance.LastCreditDate.HasValue &&
                    balance.LastCreditDate.Value.Month == today.Month &&
                    balance.LastCreditDate.Value.Year == today.Year)
                    continue;

                bool probationEndCreditDone =
                    hasProbation &&
                    balance.LastCreditDate.HasValue &&
                    DateOnly.FromDateTime(balance.LastCreditDate.Value.Date) == probationEnd;

                if (!isProbationEndDay)
                {
                    if (inProbation && !(shouldCredit && today.Day == dojDay))
                        continue;


                    if (emp.EmploymentDetails.ConfirmationDate.HasValue && today < emp.EmploymentDetails.ConfirmationDate.Value)
                        continue;

                    if (cycle == "Monthly" && today.Day == 1 && !probationEndCreditDone)
                    {
                        creditAmount = policy.LeaveCount;
                        shouldCredit = true;
                    }
                    else if (cycle == "Quarterly" &&
                             new[] { 1, 4, 7, 10 }.Contains(today.Month) &&
                             today.Day == 1)
                    {
                        creditAmount = policy.LeaveCount;
                        shouldCredit = true;
                    }
                    else if (cycle == "Yearly" &&
                             today == DateOnly.FromDateTime(cyStart.Date) &&
                             today > probationEnd)
                    {
                        creditAmount = policy.LeaveCount;
                        shouldCredit = true;
                    }
                    else if (cycle == "DOJ" && today.Day == dojDay)
                    {
                        creditAmount = policy.LeaveCount;
                        shouldCredit = true;
                    }
                }

                if (!shouldCredit || creditAmount == 0m)
                    continue;

                if (today == DateOnly.FromDateTime(cyStart.Date))
                {
                    if (!policy.CarryForward)
                        balance.LeaveCount = 0;
                    else if (policy.LeaveAccumulationLimit.HasValue &&
                             balance.LeaveCount > policy.LeaveAccumulationLimit.Value)
                        balance.LeaveCount = policy.LeaveAccumulationLimit.Value;
                }

                balance.LeaveCount += creditAmount;

                if (policy.LeaveAccumulationLimit.HasValue &&
                    balance.LeaveCount > policy.LeaveAccumulationLimit.Value)
                    balance.LeaveCount = policy.LeaveAccumulationLimit.Value;

                if (policy.LapseDays.HasValue)
                {
                    DateTime lapseDate = cyStart.AddDays(Convert.ToDouble(policy.LapseDays.Value));
                    if (today >= DateOnly.FromDateTime(lapseDate))
                        balance.LeaveCount = 0;
                }

                if (!policy.NegativeBalanceAllow && balance.LeaveCount < 0)
                    balance.LeaveCount = 0;

                balance.LastCreditDate = today.ToDateTime(new TimeOnly(0,0));
                await _db.SaveChangesAsync();
            }
        }
    }
}
