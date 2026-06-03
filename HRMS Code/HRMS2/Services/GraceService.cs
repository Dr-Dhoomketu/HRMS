using DocumentFormat.OpenXml.InkML;
using HRMS2.Data;
using HRMS2.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Services
{
    public class GraceService : IGraceService
    {

        private readonly HRMSDbContext _db;

        public GraceService(HRMSDbContext db)
        {
            _db = db;
        }
        #region Deductions
        public async Task<int> DeductLeave(LateComingPolicy policy, int totalLateMinutes, int employeeId)
        {
            if (policy == null || !policy.LeaveDeductionStatus)
                throw new Exception("Policy not valid.");

            if (totalLateMinutes < policy.LeaveDeductionConditionMinutes)
                return totalLateMinutes;

            int deductionCount = policy.LeaveDeductionCycle ? totalLateMinutes / policy.LeaveDeductionConditionMinutes : 1;

            double totalLeaveToDeduct = deductionCount * policy.LeaveDeduction;

            var priorities = policy.LeavePriorities?.Where(x => x.LeaveTypeId.HasValue).OrderBy(x => x.PriorityOrder).ToList();

            if (priorities == null || !priorities.Any())
                throw new Exception("No leave priority defined.");

            var leaveBalances = await _db.LeaveBalanceDetails.Where(x => x.EmployeeId == employeeId).ToListAsync();

            List<LeaveBalanceTransaction> transactions = new List<LeaveBalanceTransaction>();

            double remainingDeduction = totalLeaveToDeduct;

            foreach (var priority in priorities)
            {
                if (remainingDeduction <= 0)
                    break;

                var leave = leaveBalances
                    .FirstOrDefault(x => x.LeaveDetailId == priority.LeaveTypeId);

                if (leave == null || leave.LeaveCount <= 0)
                    continue;

                decimal deductAmount = Math.Min(leave.LeaveCount, (decimal)remainingDeduction);

                if (deductAmount <= 0)
                    continue;

                decimal previousBalance = leave.LeaveCount;
                leave.LeaveCount -= deductAmount;

                decimal newBalance = leave.LeaveCount;

                remainingDeduction -= (double)deductAmount;

                transactions.Add(new LeaveBalanceTransaction
                {
                    EmployeeId = employeeId,
                    LeaveDetailId = leave.Id,
                    PreviousBalance = previousBalance,
                    CreditAmount = 0,
                    DeditAmount = deductAmount,
                    NewBalance = newBalance,
                    CreditDate = DateTime.Now,
                    CreditType = "DEBIT",
                    Remarks = "Late Coming / Early Going Penalty"
                });
            }

            // ✅ Optional: If still remaining, you can handle LOP (Loss of Pay)
            if (remainingDeduction > 0)
            {
                // Handle unpaid leave / LOP
                // Example:
                // await ApplyLossOfPay(employeeId, remainingDeduction);
                //Have to Work Later.
            }
            await _db.LeaveBalanceTransactions.AddRangeAsync(transactions);

            await _db.SaveChangesAsync();

            int minutesPerCycle = policy.LeaveDeductionConditionMinutes;

            int totalMinutesDeducted = deductionCount * minutesPerCycle;

            int leftoverMinutes = totalLateMinutes - totalMinutesDeducted;

            return leftoverMinutes;

        }

        public async Task<int> DeductAttendance(LateComingPolicy policy, int totalLateMinutes, int employeeId, DateTime attendanceDate)
        {
            if (policy == null || !policy.AttendanceDeductionStatus)
                throw new Exception("Policy not valid.");

            if (totalLateMinutes < policy.AttendanceDeductionConditionMinutes)
                return totalLateMinutes;

            int deductionCount = policy.AttendanceDeductionCycle ? totalLateMinutes / policy.AttendanceDeductionConditionMinutes : 1;

            double totalAttendanceToDeduct = deductionCount * policy.AttendanceDeduction;

            _db.Penalties.Add(new Penalty
            {
                EmployeeId = employeeId,
                PenaltyDate = attendanceDate,
                PenaltyType = "LateComing",
                PenaltyAmount = (decimal)totalAttendanceToDeduct,
                PenaltyReason = $"Deducted of {totalAttendanceToDeduct} Pay Days for {totalLateMinutes} late minutes as per policy.",
                CreatedBy = "System",
                CreatedOn = DateTime.Now,
            });
            await _db.SaveChangesAsync();

            int minutesPerCycle = policy.AttendanceDeductionConditionMinutes;

            int totalMinutesDeducted = deductionCount * minutesPerCycle;

            int leftoverMinutes = totalLateMinutes - totalMinutesDeducted;

            return leftoverMinutes;
        }

        public async Task<int> DeductSalary(LateComingPolicy policy, int totalLateMinutes, int employeeId, DateTime attendanceDate)
        {
            if (policy == null || !policy.SalaryDeductionStatus)
                throw new Exception("Policy not valid.");

            if (totalLateMinutes < policy.SalaryDeductionConditionMinutes)
                return totalLateMinutes;

            int deductionCount = policy.SalaryDeductionCycle ? totalLateMinutes / policy.SalaryDeductionConditionMinutes : 1;

            double totalSalaryToDeduct = deductionCount * policy.SalaryDeduction;

            _db.PayrollEmployeeDeductions.Add(new PayrollEmployeeDeduction
            {
                Amount = (decimal)totalSalaryToDeduct,
                Year = attendanceDate.Year,
                Month = attendanceDate.Month,
                EmployeeId = employeeId,
                CreatedDate = DateTime.Now,
                HeadName = "LateComing",
                CompanyId = policy.CompanyId,
                LocationId = policy.LocationId ?? 0
            });

            await _db.SaveChangesAsync();

            int minutesPerCycle = policy.SalaryDeductionConditionMinutes;

            int totalMinutesDeducted = deductionCount * minutesPerCycle;

            int leftoverMinutes = totalLateMinutes - totalMinutesDeducted;

            return leftoverMinutes;
        }
        #endregion

        private async Task<LateComingPolicy?> GetApplicablePolicy(int employeeId)
        {
            var emp = await _db.Employees
                .Include(x => x.EmploymentDetails)
                .FirstOrDefaultAsync(x => x.Id == employeeId);

            if (emp == null) return null;

            var companyId = emp.EmploymentDetails.CompanyId;
            var locationId = emp.EmploymentDetails.LocationId;
            var categoryId = emp.EmploymentDetails.EmployeeCategoryId;

            var policy = await _db.LateComingPolicies
                .Include(p => p.CategoryBinds)
                .Include(x => x.LeavePriorities)
                .Where(p =>
                    p.Status &&
                    p.CompanyId == companyId &&
                    (p.LocationId == locationId || p.LocationId == 0 || p.LocationId == null)
                )
                .OrderByDescending(p =>
                    // Priority 1: Category match
                    categoryId != null && p.CategoryBinds.Any(cb => cb.CategoryId == categoryId))
                .ThenByDescending(p =>
                    // Priority 2: Exact location
                    p.LocationId == locationId)
                .ThenByDescending(p =>
                    // Priority 3: Latest policy (optional but useful)
                    p.Id)
                .FirstOrDefaultAsync();

            return policy;
        }
        #region Evaluate Grace
        public async Task EvaluateGraceInTime(string empCode, DateOnly attDate, Attendance? attendance)
        {
            await EvaluateGrace(empCode, attDate, isInTime: true, attendance);
        }

        public async Task EvaluateGraceOutTime(string empCode, DateOnly attDate, Attendance? attendance)
        {
            await EvaluateGrace(empCode, attDate, isInTime: false, attendance);
        }

        private async Task EvaluateGrace(string empCode, DateOnly attDate, bool isInTime, Attendance? attendance)
        {
            try
            {
                var emp = await _db.Employees
                    .Include(x => x.EmploymentDetails)
                    .FirstOrDefaultAsync(x => x.EmployeeCode == empCode);

                if (emp == null) return;

                if (attendance == null)
                {
                    attendance = await _db.Attendance
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeId == emp.Id &&
                        DateOnly.FromDateTime(x.ADate) == attDate);
                }

                var empShift = await _db.EmployeeShifts
                    .Include(x => x.Shift)
                    .FirstOrDefaultAsync(x =>
                        x.EmployeeId == emp.Id &&
                        DateOnly.FromDateTime(x.ShiftDate) == attDate);

                if (attendance == null || empShift?.Shift == null)
                    return;

                var policy = await GetApplicablePolicy(emp.Id);
                if (policy == null)
                    return;

                // Check if this function should run
                if (isInTime && !policy.InTimeStatus) return;
                if (!isInTime && !policy.OutTimeStatus) return;

                var grace = await _db.GracePeriods
                    .FirstOrDefaultAsync(x => x.EmployeeId == emp.Id && x.IsActive);

                if (grace == null) return;

                long userTime = isInTime
                    ? attendance.InTime?.Ticks ?? 0
                    : attendance.OutTime?.Ticks ?? 0;

                if (userTime == 0) return;

                TimeOnly shiftTime = isInTime
                    ? TimeOnly.FromTimeSpan(empShift.Shift.StartTime)
                    : TimeOnly.FromTimeSpan(empShift.Shift.EndTime);

                long shiftTicks = shiftTime.Ticks;

                if (isInTime)
                {
                    await HandleInTime(policy, grace, attendance, attDate, userTime, shiftTicks, shiftTime);
                }
                else
                {
                    await HandleOutTime(policy, grace, attendance, attDate, userTime, shiftTicks, shiftTime);
                }

                await _db.SaveChangesAsync();
            }
            catch (Exception)
            {
                return;
            }
        }

        private async Task HandleInTime(LateComingPolicy policy, GracePeriod grace, Attendance attendance, DateOnly attDate, long userInTime, long shiftInTime, TimeOnly shiftStart)
        {
            long minInTime = policy.InTimeTempGraceStatus
                ? shiftStart.AddMinutes(-policy.InTimeTempGraceConditionMinutes).Ticks
                : -1;

            long maxInTime = policy.InTimeHLFStatus
                ? shiftStart.AddMinutes(policy.InTimeHLFConditionMinutes).Ticks
                : -1;

            bool hasTempGrace =
                grace.TempGraceFromDate != null &&
                grace.TempGraceToDate != null &&
                grace.TempGraceFromDate <= attDate &&
                grace.TempGraceToDate >= attDate;

            // ✅ Perfect timing
            if ((minInTime != -1 && minInTime <= userInTime && userInTime <= shiftInTime)
                || (minInTime == -1 && userInTime <= shiftInTime))
                return;

            // ✅ Early Coming → Give Temp Grace
            if (minInTime != -1 && userInTime <= minInTime)
            {
                grace.TempGraceFromDate = policy.TempGraceValidFromToday ? attDate : attDate.AddDays(1);
                grace.TempGraceToDate = policy.TempGraceValidFromToday
                    ? attDate.AddDays(policy.TempGraceValidityDays)
                    : attDate.AddDays(1 + policy.TempGraceValidityDays);

                grace.TempGrace = policy.InTimeTempGraceDuration;
                return;
            }

            // ✅ Late Coming
            if (userInTime > shiftInTime)
            {
                int minutes = (int)TimeSpan.FromTicks(userInTime - shiftInTime).TotalMinutes;

                int tempGrace = hasTempGrace ? grace.TempGrace : 0;
                int tempDiff = tempGrace - minutes;

                if (tempDiff < 0)
                {
                    grace.TempGrace = 0;
                    grace.TempGraceFromDate = null;
                    grace.TempGraceToDate = null;

                    int graceDiff = grace.Grace - Math.Abs(tempDiff);

                    if (graceDiff < 0)
                    {
                        grace.Grace = 0;
                        grace.LateDuration += Math.Abs(graceDiff);
                        grace.ProcessedLateDuration += Math.Abs(graceDiff);
                        int totalLateMinutes = grace.ProcessedLateDuration;
                        int leaveDeductedMinutes = totalLateMinutes;
                        int attendanceDeductedMinutes = totalLateMinutes;
                        int salaryDeductedMinutes = totalLateMinutes;
                        if (policy.AttendanceDeductionStatus && !policy.AttendanceDeductionAtMonthEnd)
                        {
                            attendanceDeductedMinutes = await DeductAttendance(policy, totalLateMinutes, grace.EmployeeId, attDate.ToDateTime(TimeOnly.MinValue));
                            if (attendanceDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = attendanceDeductedMinutes;
                            }
                        }

                        if (policy.LeaveDeductionStatus && !policy.LeaveDeductionAtMonthEnd)
                        {
                            leaveDeductedMinutes = await DeductLeave(policy, totalLateMinutes, grace.EmployeeId);
                            if (leaveDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = leaveDeductedMinutes;
                            }
                        }
                        if (policy.SalaryDeductionStatus && !policy.SalaryDeductionAtMonthEnd)
                        {
                            salaryDeductedMinutes = await DeductSalary(policy, totalLateMinutes, grace.EmployeeId, attDate.ToDateTime(TimeOnly.MinValue));
                            if (salaryDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = salaryDeductedMinutes;
                            }
                        }

                        if (policy.LateDurationResetAtDeduction && (leaveDeductedMinutes != totalLateMinutes || attendanceDeductedMinutes != totalLateMinutes || salaryDeductedMinutes != totalLateMinutes))
                        {
                            grace.LateDuration = 0;
                        }
                    }
                    else
                    {
                        grace.Grace = graceDiff;
                    }
                }
                else
                {
                    grace.TempGrace = tempDiff;
                }

                // Half Day / Absent
                if (maxInTime != -1 && userInTime >= maxInTime)
                {
                    if (policy.HLFStatus)
                        attendance.Status = "HLF";
                    else if (policy.AbsentStatus)
                        attendance.Status = "A";
                }
            }
        }

        private async Task HandleOutTime(LateComingPolicy policy, GracePeriod grace, Attendance attendance, DateOnly attDate, long userOutTime, long shiftOutTime, TimeOnly shiftEnd)
        {
            long maxOutTime = policy.OutTimeTempGraceStatus
                ? shiftEnd.AddMinutes(policy.OutTimeTempGraceConditionMinutes).Ticks
                : -1;

            long minOutTime = policy.OutTimeHLFStatus
                ? shiftEnd.AddMinutes(-policy.OutTimeHLFConditionMinutes).Ticks
                : -1;

            bool hasTempGrace =
                grace.TempGraceFromDate != null &&
                grace.TempGraceToDate != null &&
                grace.TempGraceFromDate <= attDate &&
                grace.TempGraceToDate >= attDate;

            // ✅ Perfect timing
            if ((maxOutTime != -1 && shiftOutTime <= userOutTime && userOutTime <= maxOutTime)
                || (maxOutTime == -1 && shiftOutTime <= userOutTime))
                return;

            // ✅ Late Going → Give Temp Grace
            if (maxOutTime != -1 && userOutTime >= maxOutTime)
            {
                if (grace.TempGraceFromDate == null)
                {
                    grace.TempGrace = policy.OutTimeTempGraceDuration;
                    grace.TempGraceFromDate = policy.TempGraceValidFromToday ? attDate : attDate.AddDays(1);
                    grace.TempGraceToDate = policy.TempGraceValidFromToday
                        ? attDate.AddDays(policy.TempGraceValidityDays)
                        : attDate.AddDays(1 + policy.TempGraceValidityDays);
                }
                else if (policy.NumberOfTempGraceAllowed == 2)
                {
                    grace.TempGrace += policy.OutTimeTempGraceDuration;
                }

                return;
            }

            // ✅ Early Going
            if (userOutTime < shiftOutTime)
            {
                int minutes = (int)TimeSpan.FromTicks(shiftOutTime - userOutTime).TotalMinutes;

                int tempGrace = hasTempGrace ? grace.TempGrace : 0;
                int tempDiff = tempGrace - minutes;

                if (tempDiff < 0)
                {
                    grace.TempGrace = 0;
                    grace.TempGraceFromDate = null;
                    grace.TempGraceToDate = null;

                    int graceDiff = grace.Grace - Math.Abs(tempDiff);

                    if (graceDiff < 0)
                    {
                        grace.Grace = 0;
                        grace.LateDuration += Math.Abs(graceDiff);
                        grace.ProcessedLateDuration += Math.Abs(graceDiff);
                        int totalLateMinutes = grace.ProcessedLateDuration;
                        int leaveDeductedMinutes = totalLateMinutes;
                        int attendanceDeductedMinutes = totalLateMinutes;
                        int salaryDeductedMinutes = totalLateMinutes;
                        if (policy.AttendanceDeductionStatus && !policy.AttendanceDeductionAtMonthEnd)
                        {
                            attendanceDeductedMinutes = await DeductAttendance(policy, totalLateMinutes, grace.EmployeeId, attDate.ToDateTime(TimeOnly.MinValue));
                            if (attendanceDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = attendanceDeductedMinutes;
                            }
                        }

                        if (policy.LeaveDeductionStatus && !policy.LeaveDeductionAtMonthEnd)
                        {
                            leaveDeductedMinutes = await DeductLeave(policy, totalLateMinutes, grace.EmployeeId);
                            if (leaveDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = leaveDeductedMinutes;
                            }
                        }
                        if (policy.SalaryDeductionStatus && !policy.SalaryDeductionAtMonthEnd)
                        {
                            salaryDeductedMinutes = await DeductSalary(policy, totalLateMinutes, grace.EmployeeId, attDate.ToDateTime(TimeOnly.MinValue));
                            if (salaryDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = salaryDeductedMinutes;
                            }
                        }

                        if (policy.LateDurationResetAtDeduction && (leaveDeductedMinutes != totalLateMinutes || attendanceDeductedMinutes != totalLateMinutes || salaryDeductedMinutes != totalLateMinutes))
                        {
                            grace.LateDuration = 0;
                        }
                    }
                    else
                    {
                        grace.Grace = graceDiff;
                    }
                }
                else
                {
                    grace.TempGrace = tempDiff;
                }

                // Half Day / Absent
                if (minOutTime != -1 && userOutTime <= minOutTime)
                {
                    if (policy.HLFStatus)
                        attendance.Status = "HLF";
                    else if (policy.AbsentStatus)
                        attendance.Status = "A";
                }
            }

            // Expire Temp Grace
            if (grace.TempGraceToDate != null && attDate >= grace.TempGraceToDate)
            {
                grace.TempGrace = 0;
                grace.TempGraceFromDate = null;
                grace.TempGraceToDate = null;
            }
        }

        public async Task EvaluateGraceGatePass(int employeeId, TimeOnly startTime, TimeOnly endTime)
        {
            try
            {
                DateOnly attDate = DateOnly.FromDateTime(DateTime.Now);

                var policy = await GetApplicablePolicy(employeeId);
                if (policy == null || !policy.GatePassStatus)
                    return;

                var grace = await _db.GracePeriods
                    .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.IsActive);

                if (grace == null)
                    return;

                long userInTime = startTime.Ticks;
                long userOutTime = endTime.Ticks;

                if (userOutTime <= userInTime)
                    return;

                int minutes = (int)TimeSpan.FromTicks(userOutTime - userInTime).TotalMinutes;

                // ✅ Check valid temp grace
                bool hasTempGrace =
                    grace.TempGraceFromDate != null &&
                    grace.TempGraceToDate != null &&
                    grace.TempGraceFromDate <= attDate &&
                    grace.TempGraceToDate >= attDate;

                int tempGrace = hasTempGrace ? grace.TempGrace : 0;
                int tempDiff = tempGrace - minutes;

                // ================= APPLY LOGIC =================
                if (tempDiff < 0)
                {
                    // Consume temp grace fully
                    grace.TempGrace = 0;
                    grace.TempGraceFromDate = null;
                    grace.TempGraceToDate = null;

                    int graceDiff = grace.Grace - Math.Abs(tempDiff);

                    if (graceDiff < 0)
                    {
                        grace.Grace = 0;
                        grace.LateDuration += Math.Abs(graceDiff);
                        grace.ProcessedLateDuration += Math.Abs(graceDiff);
                        int totalLateMinutes = grace.ProcessedLateDuration;
                        int leaveDeductedMinutes = totalLateMinutes;
                        int attendanceDeductedMinutes = totalLateMinutes;
                        int salaryDeductedMinutes = totalLateMinutes;
                        if (policy.AttendanceDeductionStatus && !policy.AttendanceDeductionAtMonthEnd)
                        {
                            attendanceDeductedMinutes = await DeductAttendance(policy, totalLateMinutes, grace.EmployeeId, attDate.ToDateTime(TimeOnly.MinValue));
                            if (attendanceDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = attendanceDeductedMinutes;
                            }
                        }

                        if (policy.LeaveDeductionStatus && !policy.LeaveDeductionAtMonthEnd)
                        {
                            leaveDeductedMinutes = await DeductLeave(policy, totalLateMinutes, grace.EmployeeId);
                            if (leaveDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = leaveDeductedMinutes;
                            }
                        }
                        if (policy.SalaryDeductionStatus && !policy.SalaryDeductionAtMonthEnd)
                        {
                            salaryDeductedMinutes = await DeductSalary(policy, totalLateMinutes, grace.EmployeeId, attDate.ToDateTime(TimeOnly.MinValue));
                            if (salaryDeductedMinutes != totalLateMinutes)
                            {
                                grace.ProcessedLateDuration = salaryDeductedMinutes;
                            }
                        }

                        if (policy.LateDurationResetAtDeduction && (leaveDeductedMinutes != totalLateMinutes || attendanceDeductedMinutes != totalLateMinutes || salaryDeductedMinutes != totalLateMinutes))
                        {
                            grace.LateDuration = 0;
                        }
                    }
                    else
                    {
                        grace.Grace = graceDiff;
                    }
                }
                else
                {
                    // Temp grace still remains
                    grace.TempGrace = tempDiff;
                }

                await _db.SaveChangesAsync();
            }
            catch (Exception)
            {
                return;
            }
        }
        #endregion


        #region Update Grace Jobs
        public async Task RunAllPolicies()
        {
            var today = DateTime.Today;
            if (today.DayOfYear == 1)
            {
                await RunMonthlyDeductions();
                await UpdateGraceByType("Yearly");
                return;
            }
            if (today.Day == 1)
            {
                await RunMonthlyDeductions();
                await ResetLateDuration();
                await UpdateGraceByType("Monthly");
                return;
            }
            if (today.DayOfWeek == DayOfWeek.Monday)
            {
                await UpdateGraceByType("Weekly");
                return;
            }
            await UpdateGraceByType("Daily");
        }
        public async Task UpdateGraceByType(string policyType)
        {
            var policies = await _db.LateComingPolicies
                .Where(x => x.Status && x.PolicyType == policyType)
                .ToListAsync();

            if (policies == null || policies.Count == 0)
                return;

            foreach (var policy in policies)
            {
                IQueryable<GracePeriod> query = _db.GracePeriods
                    .Where(x => x.IsActive &&
                                x.Employee.EmploymentDetails.CompanyId == policy.CompanyId);

                // Apply Location filter properly
                if (policy.LocationId != null && policy.LocationId != 0)
                {
                    query = query.Where(x =>
                        x.Employee.EmploymentDetails.LocationId == policy.LocationId);
                }

                // Apply Category filter
                if (policy.CategoryBinds != null && policy.CategoryBinds.Count > 0)
                {
                    var categoryIds = policy.CategoryBinds.Select(x => x.CategoryId).ToList();

                    query = query.Where(x =>
                        categoryIds.Contains(x.Employee.EmploymentDetails.EmployeeCategoryId.Value));
                }

                var graces = await query.ToListAsync();

                graces.ForEach(x => x.Grace = policy.GraceDuration);
            }
            await _db.SaveChangesAsync();
        }
        public async Task UpdateGrace(LateComingPolicy policy)
        {
            // ✅ Step 1: Get all employees under this policy scope
            var employeesQuery = _db.Employees
                .Include(e => e.EmploymentDetails)
                .Where(e => e.EmploymentDetails.CompanyId == policy.CompanyId);

            // Location filter
            if (policy.LocationId != 0 && policy.LocationId != null)
            {
                employeesQuery = employeesQuery
                    .Where(e => e.EmploymentDetails.LocationId == policy.LocationId);
            }

            // Category filter
            if (policy.CategoryBinds != null && policy.CategoryBinds.Any())
            {
                var categoryIds = policy.CategoryBinds.Select(x => x.CategoryId).ToList();

                employeesQuery = employeesQuery
                    .Where(e =>
                        e.EmploymentDetails.EmployeeCategoryId != null &&
                        categoryIds.Contains(e.EmploymentDetails.EmployeeCategoryId.Value));
            }

            var employees = await employeesQuery.ToListAsync();

            // ✅ Step 2: Get existing grace records
            var employeeIds = employees.Select(e => e.Id).ToList();

            var existingGraces = await _db.GracePeriods
                .Where(g => employeeIds.Contains(g.EmployeeId))
                .ToListAsync();

            // Convert to dictionary for fast lookup
            var graceDict = existingGraces.ToDictionary(g => g.EmployeeId);

            // ✅ Step 3: Loop all employees
            foreach (var emp in employees)
            {
                if (!graceDict.TryGetValue(emp.Id, out var grace))
                {
                    // 🔹 CREATE new GracePeriod
                    grace = new GracePeriod
                    {
                        EmployeeId = emp.Id
                    };

                    await _db.GracePeriods.AddAsync(grace);
                }

                // 🔹 RESET + APPLY POLICY
                if (policy.Status)
                {
                    grace.Grace = policy.GraceDuration;
                    grace.IsActive = true;
                }
                else
                {
                    grace.Grace = 0;
                    grace.IsActive = false;
                }

                // Reset runtime values
                grace.TempGrace = 0;
                grace.TempGraceFromDate = null;
                grace.TempGraceToDate = null;
                grace.LateDuration = 0;
                grace.ProcessedLateDuration = 0;
                grace.AttendanceDeducted = 0;
                grace.LeaveDeducted = 0;
            }

            await _db.SaveChangesAsync();
        }

        public async Task UpdateEmployeeGrace(int EmployeeId)
        {
            var emp = await _db.Employees
                .Include(x => x.EmploymentDetails)
                .FirstOrDefaultAsync(x => x.Id == EmployeeId);

            if (emp == null) return;

            var grace = await _db.GracePeriods
                .FirstOrDefaultAsync(x => x.EmployeeId == EmployeeId);


            var policy = await GetApplicablePolicy(EmployeeId);

            if (grace == null)
            {
                grace = new GracePeriod
                {
                    EmployeeId = EmployeeId
                };

                await _db.GracePeriods.AddAsync(grace);
            }

            if (policy == null)
            {
                grace.Grace = 0;
                grace.IsActive = false;
            }
            else
            {
                grace.Grace = policy.GraceDuration;
                grace.IsActive = policy.Status;
            }
            await _db.SaveChangesAsync();
        }

        public async Task RunMonthlyDeductions()
        {
            var policies = await _db.LateComingPolicies
                .Where(x => x.Status && (x.LeaveDeductionAtMonthEnd || x.AttendanceDeductionAtMonthEnd))
                .Include(x => x.LeavePriorities)
                .ToListAsync();
            if (policies == null || policies.Count == 0)
                return;
            foreach (var policy in policies)
            {
                IQueryable<GracePeriod> query = _db.GracePeriods
                    .Where(x => x.IsActive && x.Employee.EmploymentDetails.CompanyId == policy.CompanyId);

                // Apply Location filter properly
                if (policy.LocationId != null && policy.LocationId != 0)
                {
                    query = query.Where(x =>
                        x.Employee.EmploymentDetails.LocationId == policy.LocationId);
                }

                // Apply Category filter
                if (policy.CategoryBinds != null && policy.CategoryBinds.Count > 0)
                {
                    var categoryIds = policy.CategoryBinds.Select(x => x.CategoryId).ToList();

                    query = query.Where(x =>
                        categoryIds.Contains(x.Employee.EmploymentDetails.EmployeeCategoryId.Value));
                }

                var graces = await query.ToListAsync();
                foreach (var grace in graces)
                {
                    if (grace.LateDuration <= 0)
                        continue;

                    int employeeId = grace.EmployeeId;
                    int totalLateMinutes = grace.ProcessedLateDuration;
                    int leaveDeductedMinutes = totalLateMinutes;
                    int attendanceDeductedMinutes = totalLateMinutes;
                    int salaryDeductedMinutes = totalLateMinutes;

                    var today = DateTime.Today;
                    DateTime prevMonthEnd = new DateTime(today.Year, today.Month, 1).AddDays(-1).Date;
                    if (policy.AttendanceDeductionStatus && policy.AttendanceDeductionAtMonthEnd)
                    {
                        attendanceDeductedMinutes = await DeductAttendance(policy, totalLateMinutes, grace.EmployeeId, prevMonthEnd);
                        if (attendanceDeductedMinutes != totalLateMinutes)
                        {
                            grace.ProcessedLateDuration = attendanceDeductedMinutes;
                        }
                    }

                    if (policy.LeaveDeductionStatus && policy.LeaveDeductionAtMonthEnd)
                    {
                        leaveDeductedMinutes = await DeductLeave(policy, totalLateMinutes, grace.EmployeeId);
                        if (leaveDeductedMinutes != totalLateMinutes)
                        {
                            grace.ProcessedLateDuration = leaveDeductedMinutes;
                        }
                    }

                    if (policy.SalaryDeductionStatus && policy.SalaryDeductionAtMonthEnd)
                    {
                        salaryDeductedMinutes = await DeductSalary(policy, totalLateMinutes, grace.EmployeeId, prevMonthEnd);
                        if (salaryDeductedMinutes != totalLateMinutes)
                        {
                            grace.ProcessedLateDuration = salaryDeductedMinutes;
                        }
                    }

                    if (policy.LateDurationResetAtDeduction && (leaveDeductedMinutes != totalLateMinutes || attendanceDeductedMinutes != totalLateMinutes))
                    {
                        grace.LateDuration = 0;
                    }
                }
            }
            await _db.SaveChangesAsync();
        }
        public async Task ResetLateDuration()
        {
            var policies = await _db.LateComingPolicies
                .Where(x => x.Status && !x.LateDurationResetAtDeduction)
                .ToListAsync();

            if (policies == null || policies.Count == 0)
                return;

            foreach (var policy in policies)
            {
                IQueryable<GracePeriod> query = _db.GracePeriods
                    .Where(x => x.IsActive &&
                                x.Employee.EmploymentDetails.CompanyId == policy.CompanyId);

                // Apply Location filter properly
                if (policy.LocationId != null && policy.LocationId != 0)
                {
                    query = query.Where(x =>
                        x.Employee.EmploymentDetails.LocationId == policy.LocationId);
                }

                // Apply Category filter
                if (policy.CategoryBinds != null && policy.CategoryBinds.Count > 0)
                {
                    var categoryIds = policy.CategoryBinds.Select(x => x.CategoryId).ToList();

                    query = query.Where(x =>
                        categoryIds.Contains(x.Employee.EmploymentDetails.EmployeeCategoryId.Value));
                }

                var graces = await query.ToListAsync();

                graces.ForEach(x => { x.LateDuration = 0; x.ProcessedLateDuration = 0; });
            }
            await _db.SaveChangesAsync();
        }

        #endregion
    }
}
