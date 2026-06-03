using Microsoft.AspNetCore.Mvc.Rendering;

public class PayrollCalculationViewModel
{
    public int CompanyId { get; set; }
    public int LocationId { get; set; }
    public int? EmployeeCategory { get; set; }

    public int Month { get; set; }
    public int Year { get; set; }
}

public class PayrollEmployeeRow
{
    public int EmployeeId { get; set; }
    public string? EmployeeCode { get; set; }
    public string? EmployeeName { get; set; }
    public string? Designation { get; set; }

    public double PresentDays { get; set; }
    public double AbsentDays { get; set; }
    public double Holidays { get; set; }
    public double WeekOffs { get; set; }
    public double LeaveDays { get; set; }

    public double ODDays { get; set; }

    public double TotalPayDays { get; set; }

    public int PenaltyDaysCount { get; set; } // number of days penalty applied
    public double LateComingPenalty { get; set; } // total penalty value for late coming
    public double TotalPenalty { get; set; } // sum of penalty values

    public bool SandwichPolicyApplied { get; set; }
}
public class PayrollEmployeeSalaryRow
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; }
    public string EmployeeName { get; set; }

    public Dictionary<string, decimal> Earnings { get; set; } = new();
    public Dictionary<string, decimal> Deductions { get; set; } = new();
    public decimal Gratuity { get; set; }

    public decimal TotalEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
}
