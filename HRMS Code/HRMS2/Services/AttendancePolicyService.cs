using DocumentFormat.OpenXml.Drawing.Charts;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Services
{
    public class AttendancePolicyService
    {
        private readonly HRMSDbContext _context;

        public AttendancePolicyService(HRMSDbContext context)
        {
            _context = context;
        }
        public async Task<PolicyEvaluationVM?> GetApplicablePolicyAsync(string attType, string employeeCode, DateTime fromDate, DateTime toDate)
        {

            var fromDateOnly = fromDate.Date;
            var toDateOnly = toDate.Date;

            var emp = await _context.Employees
                .Where(e => e.EmployeeCode == employeeCode)
                .Select(e => new { e.EmploymentDetails.CompanyId, e.EmploymentDetails.LocationId })
                .FirstOrDefaultAsync();

            if (emp == null)
                return null;

            string strPolicyType = "", strSelectionCriteria = "";
            if (attType == "COF")
            {
                strPolicyType = "COF";
                strSelectionCriteria = "WorkingHours";
            }
            else if (attType == "OT")
            {
                strPolicyType = "OT";
                strSelectionCriteria = "WorkingHours";
            }
            else if (attType == "OD")
            {
                strPolicyType = "OD";
                strSelectionCriteria = "WorkingHours";
            }

            var attTypePolicies = _context.PolicyMasters.Where(t => t.PolicyType == strPolicyType);

            var policyConditions = await attTypePolicies
                .Where(pm =>
                    pm.Ref_CompanyId == emp.CompanyId &&
                    pm.Ref_LocationId == emp.LocationId &&
                    (pm.EffectiveFrom <= fromDateOnly) &&
                    (pm.EffectiveTo == null || pm.EffectiveTo >= toDateOnly) &&
                    (pm.FromDate == null || pm.FromDate <= fromDateOnly) &&
                    (pm.ToDate == null || pm.ToDate >= toDateOnly)
                )
                .SelectMany(pm => _context.PolicyConditions
                    .Where(pc =>
                        pc.PolicyId == pm.PolicyId &&
                        pc.SelectionCriteria == strSelectionCriteria))
                .ToListAsync();

            if (!policyConditions.Any())
                return null;

            if (attType == "OD")
            {
                var employeeShifts = _context.ShiftMasters
                                .Where(pm =>
                                    pm.Ref_CompanyId == emp.CompanyId &&
                                    pm.Ref_LocationId == emp.LocationId
                                ).ToList();

                // evaluate each shift to find one that applies (overlaps request)
                ApplicableShiftResultVM? applicable = null;
                foreach (var shift in employeeShifts)
                {
                    var diff = GetShiftStartDifference(shift, fromDate);
                    if (diff == null || diff.Duration <= TimeSpan.MinValue)
                        continue;  // This shift does not apply

                    // OPTIONAL: pick first valid
                    applicable = diff;
                    break;
                }

                if (applicable != null)
                {
                    var r = await CalculatePolicySlabForODAsync(strPolicyType, strSelectionCriteria, policyConditions, applicable);
                    return r;
                }
            }
            else
            {
                var r = await CalculatePolicySlabAsync(strPolicyType, strSelectionCriteria, policyConditions, fromDate, toDate);
                return r;
            }
            return null;
        }

        public async Task<PolicyEvaluationVM?> CalculatePolicySlabAsync(string strPolicyType, string strSelectionCriteria, List<PolicyCondition> policyConditions, DateTime fromDate, DateTime toDate)
        {

            decimal totalHours = (decimal)(toDate - fromDate).TotalHours;

            if (policyConditions == null || !policyConditions.Any())
                return null;

            // (a) & (b) – compute overall min / max from all slabs of this policy
            var minHours = policyConditions
                .Where(c => c.MinRange.HasValue)
                .Select(c => c.MinRange!.Value)
                .DefaultIfEmpty()
                .Min();

            var maxHours = policyConditions
                .Where(c => c.MaxRange.HasValue)
                .Select(c => c.MaxRange!.Value)
                .DefaultIfEmpty()
                .Max();

            foreach (var cond in policyConditions)
            {
                bool fitsMin = cond.MinRange == null || totalHours >= cond.MinRange;
                bool fitsMax = cond.MaxRange == null || totalHours <= cond.MaxRange;

                if (fitsMin && fitsMax)
                {
                    return new PolicyEvaluationVM
                    {
                        PolicyId = cond.PolicyId,
                        ConditionId = cond.ConditionId,
                        SelectionCriteria = cond.SelectionCriteria,
                        MinimumHoursToApply = minHours,
                        MaximumHoursAllowed = maxHours,
                        Value = cond.Value
                    };
                }
            }

            return null;
        }

        public async Task<PolicyEvaluationVM?> CalculatePolicySlabForODAsync(string strPolicyType, string strSelectionCriteria, List<PolicyCondition> policyConditions, ApplicableShiftResultVM applicableShift)
        {
            if (applicableShift == null)
                return null;

            // (a) & (b) – compute overall min / max from all slabs of this policy
            var minHours = policyConditions
                .Where(c => c.MinRange.HasValue)
                .Select(c => c.MinRange!.Value)
                .DefaultIfEmpty()
                .Min();

            var maxHours = policyConditions
                .Where(c => c.MaxRange.HasValue)
                .Select(c => c.MaxRange!.Value)
                .DefaultIfEmpty()
                .Max();

            foreach (var cond in policyConditions)
            {
                bool fitsMin = cond.MinRange == null || applicableShift.Hours >= cond.MinRange;
                bool fitsMax = cond.MaxRange == null || applicableShift.Hours <= cond.MaxRange;

                if (fitsMin && fitsMax)
                {
                    return new PolicyEvaluationVM
                    {
                        PolicyId = cond.PolicyId,
                        ConditionId = cond.ConditionId,
                        SelectionCriteria = cond.SelectionCriteria,
                        MinimumHoursToApply = minHours,
                        MaximumHoursAllowed = maxHours,
                        Value = cond.Value,
                        Shift = applicableShift
                    };
                }
            }

            return null;
        }

        private ApplicableShiftResultVM? GetShiftStartDifference(ShiftMaster shift, DateTime fromDate)
        {
            var candidates = new List<DateTime>
            {
                fromDate.Date.AddDays(-1),
                fromDate.Date
            };

            candidates = candidates.OrderBy(d => d).ToList();
            DateTime? bestShiftStart = null;

            foreach (var day in candidates)
            {
                var (shiftStart, shiftEnd) = GetShiftWindow(shift, day);

                // Case 1: fromDate falls inside this shift window
                if (fromDate >= shiftStart && fromDate <= shiftEnd)
                {
                    bestShiftStart = shiftStart;
                    break;
                }

                // Case 2: fromDate is BEFORE shift start but on same calendar day (valid comparison)
                if (fromDate.Date == day && fromDate < shiftStart)
                {
                    bestShiftStart = shiftStart;
                    break;
                }
            }

            // If still no matching shift window → return null
            if (bestShiftStart == null)
                return null;

            var start = bestShiftStart.Value;

            // If the request time is BEFORE shift start → no duration to compare
            if (fromDate < start)
            {
                return null;
            }

            // Normal duration calculation
            var duration = fromDate - start;
            decimal hours = (decimal)duration.TotalHours;

            return new ApplicableShiftResultVM
            {
                Shift = shift,
                Duration = duration,
                Hours = hours,
                FromIsAfterShiftStart = true,
                ShiftStart = start
            };
        }


        // Helper: compute shift start/end DateTime for a given reference date (handles night shift)
        private (DateTime ShiftStart, DateTime ShiftEnd) GetShiftWindow(ShiftMaster shift, DateTime referenceDate)
        {
            var shiftStart = referenceDate.Date.Add(shift.StartTime);
            var shiftEnd = referenceDate.Date.Add(shift.EndTime);

            // Night shift or when EndTime <= StartTime means end is next day
            if (shift.IsNightShift || shift.EndTime <= shift.StartTime)
            {
                // ensure end is next day relative to the start
                if (shiftEnd <= shiftStart)
                    shiftEnd = shiftEnd.AddDays(1);
            }

            return (shiftStart, shiftEnd);
        }

    }
}
