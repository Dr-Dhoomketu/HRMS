using System.ComponentModel.DataAnnotations;


namespace HRMS2.Models
{
    public class LateComingPolicy
    {
        [Key]
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public CompanyMaster? Company { get; set; }
        public int? LocationId { get; set; }
        public LocationMaster? Location { get; set; }
        public ICollection<LateComingPolicyCategoryBind>? CategoryBinds { get; set; }
        public int GraceDuration { get; set; } // Duration of grace period in minutes for both late coming and early going given to Employee
        public required string PolicyType { get; set; } //Whether the Grace is given Monthly or Weekly or Daily basis.
        public bool LateDurationResetAtDeduction { get; set; } // Whether the late coming duration will be reset after deduction or at month end.
        public bool Status { get; set; } // Whether the policy is active or not. 
        public DateOnly FromDate { get; set; }
        public DateOnly? ToDate { get; set; }
        public bool InTimeStatus { get; set; } //Grace period will be given for in time or not
        public bool OutTimeStatus { get; set; } //Grace period will be given for out time or not
        public bool GatePassStatus { get; set; } //Grace period will be given for GatePass or not
        #region Temporary Grace
        public bool InTimeTempGraceStatus { get; set; } // Whether temporary grace will be given for early coming or not
        public int InTimeTempGraceDuration { get; set; } // Duration of temporary grace in minutes
        public int InTimeTempGraceConditionMinutes { get; set; } // X minutes early coming after which temporary grace will be given

        public bool OutTimeTempGraceStatus { get; set; } // Whether temporary grace will be given for late going or not
        public int OutTimeTempGraceDuration { get; set; } // Duration of temporary grace in minutes
        public int OutTimeTempGraceConditionMinutes { get; set; } // X minutes late going after which temporary grace will be given

        public int NumberOfTempGraceAllowed { get; set; } // Number of temporary grace allowed for an employee at a time, example 1 then temp grace will be given at either in time or out time, if 2, then given at both in time and out time. 
        public int TempGraceValidityDays { get; set; } // Number of days for which the temporary grace will be valid from the date of issue
        public bool TempGraceEnabled { get; set; } // Whether temporary grace will be enabled or not.
        public bool TempGraceValidFromToday { get; set; } // Whether the temporary grace will be valid from today or not, if false then valid from the date of issue of temp grace 
        #endregion
        #region Attendance Rules (With Grace)
        public bool InTimeHLFStatus { get; set; } // Whether Half Day will be given for late coming or not
        public int InTimeHLFConditionMinutes { get; set; } // X minutes late coming after which Half Day will be marked

        public bool OutTimeHLFStatus { get; set; } // Whether Half Day will be given for early going or not
        public int OutTimeHLFConditionMinutes { get; set; } // X minutes early going before which Half Day will be marked

        public bool HLFStatus { get; set; } // Whether Half Day Rule will be enabled or not.
        public bool AbsentStatus { get; set; } // Whether employee will be marked absent after both Late Coming and Early Going together or not.

        #endregion

        #region Attendance Deduction (After Grace)
        public bool AttendanceDeductionStatus { get; set; } // Whether attendance deduction will be given for late coming or early going after grace period or not.
        public double AttendanceDeduction { get; set; } // Y amount of attendance to be deducted after grace period
        public int AttendanceDeductionConditionMinutes { get; set; } // Every X minutes late coming or early going after grace period will deduct Y amount of attendance
        public bool AttendanceDeductionAtMonthEnd { get; set; } // Whether the attendance deduction will be done at the end of the month or whenever condition is met.
        public bool AttendanceDeductionCycle { get; set; } // Whether the attendance deduction will be done one time or multiple times in a month whenever condition is met.
        #endregion
        
        #region Leave Deduction
        public bool LeaveDeductionStatus { get; set; } // Whether leave deduction will be given for late coming or early going or not.
        public double LeaveDeduction { get; set; } // Y amount of leave to be deducted
        public int LeaveDeductionConditionMinutes { get; set; } // Every X minutes late will deduct Y amount of leave
        public bool LeaveDeductionAtMonthEnd { get; set; } // Whether the leave deduction will be done at the end of the month or whenever condition is met.
        public ICollection<LateComingPolicyLeavePriority>? LeavePriorities { get; set; } // Leave Priority Order
        public bool LeaveDeductionCycle { get; set; } // Whether the leave deduction will be done one time or multiple times in a month whenever condition is met.
        #endregion

        #region Salary Deduction
        public bool SalaryDeductionStatus { get; set; } // Whether salary deduction will be given for late coming or early going after grace period or not.
        public double SalaryDeduction { get; set; } // Y amount of salary to be deducted after grace period
        public int SalaryDeductionConditionMinutes { get; set; } // Every X minutes late coming or early going after grace period will deduct Y amount of salary
        public bool SalaryDeductionAtMonthEnd { get; set; } // Whether the salary deduction will be done at the end of the month or whenever condition is met.
        public bool SalaryDeductionCycle { get; set; } // Whether the salary deduction will be done one time or multiple times in a month whenever condition is met.
        #endregion

    }
    public class LateComingPolicyLeavePriority
    {
        public int Id { get; set; }

        public int LateComingPolicyId { get; set; }

        public int? LeaveTypeId { get; set; }

        public int PriorityOrder { get; set; }
    }
    public class LateComingPolicyCategoryBind
    {
        public int LateComingPolicyId { get; set; }
        public LateComingPolicy? LateComingPolicy { get; set; }

        public int CategoryId { get; set; }
        public CategoryMaster? Category { get; set; }
    }
    public class LeavePriorityDTO
    {
        public int? LeaveTypeId { get; set; }  // 🔥 string now
        public int Order { get; set; }

    }
}
