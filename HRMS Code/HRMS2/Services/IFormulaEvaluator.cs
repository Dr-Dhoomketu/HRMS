using HRMS2.Models;

namespace HRMS2.Services
{
    public interface IFormulaEvaluator
    {
        decimal Evaluate(string formula, IDictionary<string, decimal> parameters);
        bool TryValidate(string formula, IEnumerable<string> allowedVariables, out string? errorMessage);
        Dictionary<string, List<EmployeeSalaryBreakup>> Calculate(Employee emp, decimal gross);
        List<string> GetEvaluationOrder(List<PayrollHead> heads);
    }
}
