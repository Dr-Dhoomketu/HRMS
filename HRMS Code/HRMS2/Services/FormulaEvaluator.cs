using System.Globalization;
using System.Text.RegularExpressions;
using HRMS2.Data;
using HRMS2.Models;
using Microsoft.EntityFrameworkCore;
using NCalc;

namespace HRMS2.Services
{
    public class FormulaEvaluator : IFormulaEvaluator
    {
        private readonly HRMSDbContext _db;
        public FormulaEvaluator(HRMSDbContext db)
        {
            _db = db;
        }

        private static readonly HashSet<string> _supportedFunctions = new(StringComparer.OrdinalIgnoreCase){
            "MIN", "MAX", "ROUND", "FLOOR", "CEIL", "ABS", "IF"
            };
        public decimal Evaluate(string formula, IDictionary<string, decimal> parameters)
        {
            if (string.IsNullOrWhiteSpace(formula)) return 0m;

            try
            {
                var expr = new Expression(formula, EvaluateOptions.IgnoreCase);
                // Parameters
                foreach (var kv in parameters)
                {
                    expr.Parameters[kv.Key] = Convert.ToDouble(kv.Value);
                }
                // Functions
                expr.EvaluateFunction += (name, args) =>
                {
                    var n = name.ToUpperInvariant();
                    if (n == "MIN")
                    {
                        if (args.Parameters.Length >= 1)
                        {
                            double min = double.PositiveInfinity;
                            foreach (var p in args.Parameters) min = Math.Min(min, Convert.ToDouble(p.Evaluate()));
                            args.Result = min;
                        }
                    }
                    else if (n == "MAX")
                    {
                        if (args.Parameters.Length >= 1)
                        {
                            double max = double.NegativeInfinity;
                            foreach (var p in args.Parameters) max = Math.Max(max, Convert.ToDouble(p.Evaluate()));
                            args.Result = max;
                        }
                    }
                    else if (n == "ROUND")
                    {
                        // ROUND(value, decimals?)
                        var v = Convert.ToDouble(args.Parameters[0].Evaluate());
                        int d = 0;
                        if (args.Parameters.Length > 1) d = Convert.ToInt32(args.Parameters[1].Evaluate());
                        args.Result = Math.Round(v, d);
                    }
                    else if (n == "FLOOR")
                    {
                        var v = Convert.ToDouble(args.Parameters[0].Evaluate());
                        args.Result = Math.Floor(v);
                    }
                    else if (n == "CEIL" || n == "CEILING")
                    {
                        var v = Convert.ToDouble(args.Parameters[0].Evaluate());
                        args.Result = Math.Ceiling(v);
                    }
                    else if (n == "ABS")
                    {
                        var v = Convert.ToDouble(args.Parameters[0].Evaluate());
                        args.Result = Math.Abs(v);
                    }
                    else
                    {
                        throw new ArgumentException($"Unsupported function: {name}");
                    }
                };
                // Allow % operator by pre-processing if user writes 0.75% or 75% maybe? We'll assume decimals only.

                var raw = expr.Evaluate();
                if (raw == null) return 0m;

                // NCalc sometimes returns int, double, decimal
                var dresult = Convert.ToDecimal(raw, CultureInfo.InvariantCulture);
                return Math.Round(dresult, 2, MidpointRounding.AwayFromZero);
            }
            catch (Exception)
            {
                throw;
            }

        }

        public bool TryValidate(string formula, IEnumerable<string> allowedVariables, out string? errorMessage)
        {
            errorMessage = null;
            if (string.IsNullOrWhiteSpace(formula)) return true;
            try
            {
                var expr = new Expression(formula, EvaluateOptions.IgnoreCase);

                // attach a handler that checks function names
                expr.EvaluateFunction += (name, args) =>
                {
                    if (!_supportedFunctions.Contains(name, StringComparer.OrdinalIgnoreCase))
                    {
                        // allow functions with numeric names? no
                        throw new ArgumentException($"Unsupported function: {name}");
                    }
                };

                // Try to set all allowed variables to 1 so that parsing works
                foreach (var v in allowedVariables)
                {
                    expr.Parameters[v] = 1.0;
                }

                // Evaluate (it will use placeholders). If evaluation throws due to unsupported function, capture.
                var abc = expr.Evaluate();
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        #region Topological Order
        public List<string> GetEvaluationOrder(List<PayrollHead> heads)
        {
            try
            {
                var headIds = heads.Select(h => h.Id).ToHashSet();

                Dictionary<string, List<string>> graph = new();//dependence graph
                Dictionary<string, int> indegree = new();

                foreach (var head in heads)
                {
                    graph[head.FormulaHeadName] = new List<string>();
                    indegree[head.FormulaHeadName] = 0;
                }

                var configs = _db.PayrollConfigurations.Where(x => headIds.Contains(x.PayrollHeadId)).Include(x => x.ConditionSets).ThenInclude(x => x.Conditions).ToList();
                var headMap = heads.ToDictionary(x => x.Id, x => x.FormulaHeadName);
                foreach (var cfg in configs)
                {
                    string headName = headMap[cfg.PayrollHeadId];
                    foreach (var set in cfg.ConditionSets)
                    {
                        HashSet<string> dependencies = new();
                        if (set.Conditions != null)
                        {
                            var temp = set.Conditions.Where(x => x.CriteriaScope == "Payroll").Select(x => x.Field).ToList();
                            dependencies.UnionWith(temp);
                        }
                        if (set.ResultType == "Formula" && !string.IsNullOrWhiteSpace(set.FormulaExpression))
                        {
                            var formula = set.FormulaExpression;
                            dependencies.UnionWith(ExtractVariables(formula));
                        }
                        if (dependencies.Count <= 0)
                            continue;
                        foreach (var dep in dependencies)
                        {
                            if (dep.Equals(headName, StringComparison.OrdinalIgnoreCase))
                                continue;
                            if (graph.ContainsKey(dep))
                            {
                                graph[dep].Add(headName);
                                indegree[headName]++;
                            }
                        }
                    }
                }

                Queue<string> q = new();

                // Add all with indegree 0
                foreach (var h in heads)
                {
                    if (indegree[h.FormulaHeadName] == 0)
                        q.Enqueue(h.FormulaHeadName);
                }

                List<string> ordered = new();

                while (q.Count > 0)
                {
                    var head = q.Dequeue();
                    ordered.Add(head);

                    foreach (var next in graph[head])
                    {
                        indegree[next]--;
                        if (indegree[next] == 0)
                            q.Enqueue(next);
                    }
                }
                if (ordered.Count != heads.Count)
                {
                    var cyclicHeads = indegree
                        .Where(x => x.Value > 0)
                        .Select(x => x.Key)
                        .ToList();

                    throw new InvalidOperationException(
                        $"Cycle detected in payroll formulas involving: {string.Join(", ", cyclicHeads)}"
                    );
                }
                return ordered;
            }
            catch (Exception)
            {
                throw;
            }
        }

        #endregion

        #region Evaluate Payroll Heads

        public Dictionary<string, List<EmployeeSalaryBreakup>> Calculate(Employee emp, decimal gross)
        {
            try
            {

                var heads = _db.PayrollHeadMasters
                    .Where(h =>
                        h.CompanyId == emp.EmploymentDetails.CompanyId &&
                        h.LocationId == emp.EmploymentDetails.LocationId &&
                        h.IsActive &&
                        h.CategoryBinds.Any(b => b.CategoryId == emp.EmploymentDetails.SalaryCategoryId)
                    )
                    .ToList();

                var data = GetEvaluationOrder(heads);

                Dictionary<string, decimal> parameters = new Dictionary<string, decimal>();
                var empData = _db.Employees
                    .Where(h => h.Id == emp.Id)
                    .Select(x => new
                    {
                        x.EmployeeCode,
                        x.Nationality,
                        Age = CalculateAge(x.DateOfBirth),
                        DepartmentName = x.EmploymentDetails.Department.DepartmentName,
                        DesignationName = x.EmploymentDetails.Designation.DesignationName,
                        SalaryCategoryName = x.EmploymentDetails.SalaryCategory.CategoryName,
                        x.EmploymentDetails.EmploymentType,
                        Grade = x.EmploymentDetails.Grade.GradeName,
                        x.Gender,
                        x.EmploymentDetails.DateOfJoining,
                        x.EmploymentDetails.ConfirmationDate,
                        x.EmploymentDetails.ProbationPeriod,
                        x.EmploymentDetails.ResignationDate,
                        x.EmploymentDetails.LastWorkingDate,
                        x.BankDetails.ESICNumber,
                        x.BankDetails.UANNumber,
                        x.BankDetails.PFNumber
                    })
                    .AsNoTracking()
                    .FirstOrDefault();
                var empParameters = empData == null
                    ? null
                    : new Dictionary<string, string?>
                    {
                        ["Age"] = empData.Age.ToString(),
                        ["Department"] = empData.DepartmentName,
                        ["Designation"] = empData.DesignationName,
                        ["EmployeeCode"] = empData.EmployeeCode,
                        ["EmploymentType"] = empData.EmploymentType,
                        ["ESICNumber"] = empData.ESICNumber,
                        ["Gender"] = empData.Gender,
                        ["Grade"] = empData.Grade,
                        ["Nationality"] = empData.Nationality,
                        ["PFNumber"] = empData.PFNumber,
                        ["UANNumber"] = empData.UANNumber,
                        ["SalaryCategory"] = empData.SalaryCategoryName,
                        ["YearsOfService"] = GetYearsOfServiceDecimal(empData.DateOfJoining).ToString(),
                    };



                parameters["Gross"] = gross;
                foreach (var i in data)
                {
                    var headId = heads
                        .Where(h => h.FormulaHeadName == i)
                        .Select(h => h.Id)
                        .FirstOrDefault();
                    if (headId == 0)
                        continue;

                    var config = _db.PayrollConfigurations
                        .Include(x => x.PayrollHead)
                        .Include(c => c.ConditionSets)
                            .ThenInclude(s => s.Conditions)
                        .FirstOrDefault(c => c.PayrollHeadId == headId);

                    if (config == null)
                        continue;
                    string? selectedFormula = null;
                    foreach (var set in config.ConditionSets.OrderBy(c => c.Prioriy).ThenByDescending(x => x.Conditions.Count()))
                    {
                        if (set.Conditions.Count == 0)//default case
                        {
                            if (set.ResultType == "Fixed")
                            {
                                parameters[i] = set.FixedValue ?? 0;
                            }
                            else
                            {
                                selectedFormula = set.FormulaExpression;
                                try
                                {
                                    decimal result = Evaluate(selectedFormula, parameters);
                                    parameters[i] = result;
                                }
                                catch (Exception ex)
                                {
                                    throw new Exception($"Failed to evaluate {i}: {ex.Message}");
                                }
                            }
                            break;
                        }
                        else
                        {
                            bool allTrue = true;
                            foreach (var condition in set.Conditions)
                            {
                                if ((condition.CriteriaScope == "Payroll" && !parameters.ContainsKey(condition.Field)) || (condition.CriteriaScope == "Employee" && !empParameters.ContainsKey(condition.Field)))
                                {
                                    allTrue = false;
                                    break;
                                }
                                if (condition.CriteriaScope == "Payroll")
                                {
                                    var leftValue = parameters[condition.Field];
                                    var rightValue = decimal.Parse(condition.FromValue ?? "0");
                                    var toValue = decimal.Parse(condition.ToValue ?? "0");
                                    switch (condition.ConditionType)
                                    {
                                        case "&gt;": if (!(leftValue > rightValue)) allTrue = false; break;
                                        case "&lt;": if (!(leftValue < rightValue)) allTrue = false; break;
                                        case "&gt;=": if (!(leftValue >= rightValue)) allTrue = false; break;
                                        case "&lt;=": if (!(leftValue <= rightValue)) allTrue = false; break;
                                        case "==": if (!(leftValue == rightValue)) allTrue = false; break;
                                        case "!=": if (!(leftValue != rightValue)) allTrue = false; break;
                                        case "Between": if (!(leftValue >= rightValue && leftValue <= toValue)) allTrue = false; break;
                                    }
                                }
                                else
                                {
                                    if (condition.Field == "YearsOfService" || condition.Field == "Age")
                                    {
                                        var leftValue = decimal.Parse(empParameters[condition.Field]);
                                        var rightValue = decimal.Parse(condition.FromValue);
                                        var toValue = decimal.Parse(condition.ToValue);
                                        switch (condition.ConditionType)
                                        {
                                            case "&gt;": if (!(leftValue > rightValue)) allTrue = false; break;
                                            case "&lt;": if (!(leftValue < rightValue)) allTrue = false; break;
                                            case "&gt;=": if (!(leftValue >= rightValue)) allTrue = false; break;
                                            case "&lt;=": if (!(leftValue <= rightValue)) allTrue = false; break;
                                            case "==": if (!(leftValue == rightValue)) allTrue = false; break;
                                            case "!=": if (!(leftValue != rightValue)) allTrue = false; break;
                                            case "Between": if (!(leftValue >= rightValue && leftValue <= toValue)) allTrue = false; break;
                                        }
                                    }
                                    else
                                    {
                                        var leftValue = empParameters[condition.Field].ToString();
                                        var rightValue = condition.FromValue;
                                        switch (condition.ConditionType)
                                        {
                                            case "==": if (!(leftValue == rightValue)) allTrue = false; break;
                                            case "!=": if (!(leftValue != rightValue)) allTrue = false; break;
                                        }
                                    }
                                }

                                if (!allTrue) break;
                            }

                            if (allTrue)
                            {
                                if (set.ResultType == "Fixed")
                                {
                                    parameters[i] = set.FixedValue ?? 0;
                                }
                                else
                                {
                                    selectedFormula = set.FormulaExpression;
                                    try
                                    {
                                        decimal result = Evaluate(selectedFormula, parameters);
                                        parameters[i] = result;
                                    }
                                    catch (Exception ex)
                                    {
                                        throw new Exception($"Failed to evaluate {i}: {ex.Message}");
                                    }
                                }
                                break;
                            }
                        }
                    }
                }
                Dictionary<string, List<EmployeeSalaryBreakup>> calculated_result = SeggregateResult(heads, parameters, emp.Id, emp.EmploymentDetails.SalaryCategoryId ?? 0).GroupBy(x => x.HeadType).ToDictionary(g => g.Key, g => g.ToList());
                return calculated_result;
            }
            catch (Exception)
            {
                throw;
            }
        }

        #endregion


        #region Helper Function

        private static HashSet<string> ExtractVariables(string formula)
        {
            var vars = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var matches = System.Text.RegularExpressions.Regex.Matches(
                formula,
                @"[A-Za-z][A-Za-z0-9_]*"
            );

            foreach (Match match in matches)
            {
                string token = match.Value;

                // Skip numbers and supported functions
                if (decimal.TryParse(token, out _)) continue;
                if (IsFunction(token)) continue;

                vars.Add(token);
            }

            return vars;
        }
        private static bool IsFunction(string name)
        {
            string[] funcs = { "MIN", "MAX", "ROUND", "FLOOR", "CEIL", "ABS", "IF" };
            return funcs.Contains(name, StringComparer.OrdinalIgnoreCase);
        }
        public static decimal? GetYearsOfServiceDecimal(DateOnly? dateOfJoining)
        {
            if (!dateOfJoining.HasValue)
                return null;

            var today = DateOnly.FromDateTime(DateTime.Now);

            if (dateOfJoining > today)
                return 0m;

            // Completed years
            int completedYears = today.Year - dateOfJoining.Value.Year;
            if (today < dateOfJoining.Value.AddYears(completedYears))
                completedYears--;

            // Last anniversary
            var lastAnniversary = dateOfJoining.Value.AddYears(completedYears);
            var nextAnniversary = lastAnniversary.AddYears(1);

            // Fraction of current year completed
            decimal daysPassed =
                (today.ToDateTime(TimeOnly.MinValue)
                - lastAnniversary.ToDateTime(TimeOnly.MinValue)).Days;

            decimal daysInYear =
                (nextAnniversary.ToDateTime(TimeOnly.MinValue)
                - lastAnniversary.ToDateTime(TimeOnly.MinValue)).Days;

            decimal fraction = daysPassed / daysInYear;

            return Math.Round(completedYears + fraction, 2); // 2 decimals
        }
        private static int CalculateAge(DateOnly dob)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            int age = today.Year - dob.Year;

            if (today < dob.AddYears(age))
                age--;

            return age;
        }
        private static List<EmployeeSalaryBreakup> SeggregateResult(List<PayrollHead> heads, Dictionary<string, decimal> parameters, int empId, int categoryId)
        {
            List<EmployeeSalaryBreakup> calculated_result = new();
            foreach (var head in heads)
            {
                if (parameters.ContainsKey(head.FormulaHeadName))
                {
                    var amount = parameters[head.FormulaHeadName];
                    EmployeeSalaryBreakup esbvm = new()
                    {
                        EmployeeId = empId,
                        PayrollHeadId = head.Id,
                        Name = head.FormulaHeadName,
                        PayrollHeadName = head.HeadName,
                        Amount = amount,
                        IsVisible = head.IsVisible,
                        HeadType = head.HeadType,
                        HeadFromDate = head.FromDate,
                        HeadToDate = head.ToDate,
                        CompanyId = head.CompanyId,
                        LocationId = head.LocationId,
                        CategoryId = categoryId
                    };
                    calculated_result.Add(esbvm);
                }
            }
            return calculated_result;
        }

        #endregion
    }
}