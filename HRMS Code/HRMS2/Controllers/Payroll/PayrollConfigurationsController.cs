using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Controllers.Payroll
{
    [Authorize]
    public class PayrollConfigurationsController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly IFormulaEvaluator _evaluator;
        private readonly IDropdownService _dps;
        private readonly List<string> empList = new()
        {
            "Age",
            "Department",
            "Designation",
            "EmployeeCode",
            "EmploymentType",
            "ESICNumber",
            "Gender",
            "Grade",
            "Nationality",
            "PFNumber",
            "SalaryCategory",
            "UANNumber",
            "YearsOfService"
        };

        public PayrollConfigurationsController(HRMSDbContext db, IFormulaEvaluator evaluator, IDropdownService dps)
        {
            _db = db;
            _evaluator = evaluator;
            _dps = dps;
        }
        #region Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null || id == 0)
            {
                return NoContent();
            }
            var config = await _db.PayrollConfigurations
                    .Include(c => c.ConditionSets)
                        .ThenInclude(cs => cs.Conditions)
                .FirstOrDefaultAsync(x => x.PayrollHeadId == id);
            PayrollConfigurationVM vm;
            if (config == null)
            {
                vm = new PayrollConfigurationVM
                {
                    Id = 0,
                    PayrollHeadId = id.Value
                };
            }
            else
            {
                vm = new PayrollConfigurationVM
                {
                    Id = config.Id,
                    PayrollHeadId = config.PayrollHeadId,
                    ConditionSets = config.ConditionSets.Select(cs => new PayrollConditionSetVM
                    {
                        Id = cs.Id,
                        CombineOperator = cs.CombineOperator,
                        ResultType = cs.ResultType,
                        FixedValue = cs.FixedValue,
                        FormulaExpression = cs.FormulaExpression,
                        Conditions = cs.Conditions.Select(c => new PayrollConditionVM
                        {
                            Id = c.Id,
                            CriteriaScope = c.CriteriaScope,
                            Field = c.Field,
                            ConditionType = c.ConditionType,
                            FromValue = c.FromValue,
                            ToValue = c.ToValue,
                        }).ToList()
                    }).ToList()
                };
            }
            await LoadDropdowns(vm.PayrollHeadId);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(PayrollConfigurationVM vm)
        {
            var head = await _db.PayrollHeadMasters.Include(x => x.Company).Include(x => x.Location).Include(x => x.CategoryBinds).Where(x => x.Id == vm.PayrollHeadId).FirstOrDefaultAsync();
            if (head == null)
            {
                return NotFound();
            }
            var allowedVars = await _db.PayrollHeadMasters.Where(x => x.CompanyId == head.CompanyId && x.LocationId == head.LocationId).Select(h => h.FormulaHeadName).ToListAsync();
            if (vm.ConditionSets != null)
            {
                foreach (var set in vm.ConditionSets)
                {
                    if (set.ResultType == "Formula" && string.IsNullOrWhiteSpace(set.FormulaExpression))
                    {
                        ModelState.AddModelError("", $"Formula expression is required for condition sets with Result Type 'Formula'");
                        TempData["ErrorMessage"] = "Formula expression is required for condition sets with Result Type 'Formula'";
                    }
                    else if (set.ResultType == "Formula" && !string.IsNullOrWhiteSpace(set.FormulaExpression))
                    {
                        if (!_evaluator.TryValidate(set.FormulaExpression, allowedVars, out var err))
                        {
                            ModelState.AddModelError("", $"Invalid formula in a condition set: {{err}}");
                            TempData["ErrorMessage"] = "Invalid formula in a condition set: {err}";
                        }
                    }
                    else if (set.ResultType == "Fixed" && set.FixedValue == null)
                    {
                        ModelState.AddModelError("", $"Fixed value is required for condition sets with Result Type 'Fixed'");
                        TempData["ErrorMessage"] = "Fixed value is required for condition sets with Result Type 'Fixed'";
                    }
                }
            }
            if (!ModelState.IsValid)
            {
                await LoadDropdowns(head.Id);
                TempData["ErrorMessage"] = "Please correct the errors and try again.";
                return View(vm);
            }
            var config = await _db.PayrollConfigurations.Include(c => c.ConditionSets).ThenInclude(s => s.Conditions).FirstOrDefaultAsync(c => c.PayrollHeadId == vm.PayrollHeadId);
            if (config == null)
            {
                config = new PayrollConfiguration
                {
                    PayrollHeadId = vm.PayrollHeadId,
                    UpdatedAt = DateTime.Now,
                    CreatedAt = DateTime.Now,
                    ConditionSets = vm.ConditionSets.Select(s => new PayrollConditionSet
                    {
                        CombineOperator = s.CombineOperator,
                        ResultType = s.ResultType,
                        FixedValue = s.FixedValue,
                        FormulaExpression = s.FormulaExpression,
                        Conditions = s.Conditions.Select(c => new PayrollCondition
                        {
                            CriteriaScope = c.CriteriaScope,
                            Field = c.Field,
                            ConditionType = c.ConditionType,
                            FromValue = c.FromValue,
                            ToValue = c.ToValue,
                        }).ToList()
                    }).ToList()
                };
                _db.PayrollConfigurations.Add(config);
            }
            else
            {
                config.UpdatedAt = DateTime.Now;
                _db.PayrollConditionSets.RemoveRange(config.ConditionSets);
                config.ConditionSets = vm.ConditionSets.Select(s => new PayrollConditionSet
                {
                    CombineOperator = s.CombineOperator,
                    ResultType = s.ResultType,
                    FixedValue = s.FixedValue,
                    FormulaExpression = s.FormulaExpression,
                    Conditions = s.Conditions.Select(c => new PayrollCondition
                    {
                        CriteriaScope = c.CriteriaScope,
                        Field = c.Field,
                        ConditionType = c.ConditionType,
                        FromValue = c.FromValue,
                        ToValue = c.ToValue,
                    }).ToList()
                }).ToList();
            }
            var categoryIds = head.CategoryBinds.Select(cb => cb.CategoryId).ToList();
            int count = _db.EmployeeSalaryBreakups
                .Where(x => x.Employee != null)
                .Where(es => categoryIds.Contains(es.Employee.EmploymentDetails.SalaryCategoryId ?? 0))
                .Where(x => x.CompanyId == head.CompanyId && x.LocationId == head.LocationId)
                .Where(x => x.BreakupToDate == null)
                .GroupBy(x => x.EmployeeId).Count();
            if (count != 0)
            {
                TempData["ErrorMessage"] = $"Payroll cannot be processed until the employee breakup for {count} employees in the selected categories is updated.";
            }
            await _db.SaveChangesAsync();
            return RedirectToAction("Details", new { id = head.Id });
        }
        #endregion
        #region Details
        public async Task<IActionResult> Details(int? id)
        {
            var head = await _db.PayrollHeadMasters.Include(x => x.Company).Include(x => x.Location).Where(x => x.Id == id).FirstOrDefaultAsync();
            if (head == null)
            {
                return NotFound();
            }
            var config = await _db.PayrollConfigurations.Include(c => c.ConditionSets).ThenInclude(s => s.Conditions).FirstOrDefaultAsync(c => c.PayrollHeadId == id);
            if (config == null) return NotFound();
            ViewBag.Head = head;
            return View(config);
        }

        #endregion
        #region Helper Methods
        public IActionResult AddSetPartial(int index)
        {
            var vm = new PayrollConditionSetVM();
            ViewData.TemplateInfo.HtmlFieldPrefix = $"ConditionSets[{index}]";
            return PartialView("_ConditionSet", vm);
        }

        public IActionResult AddConditionPartial(int setIndex, int conditionIndex)
        {
            var vm = new PayrollConditionVM();
            ViewData.TemplateInfo.HtmlFieldPrefix = $"ConditionSets[{setIndex}].Conditions[{conditionIndex}]";
            ViewBag.SetIndex = setIndex;

            return PartialView("_Condition", vm);
        }

        [HttpPost]
        public async Task<JsonResult> ValidateFormula([FromBody] FormulaValidateRequest req)
        {
            if (req.Formula != null && req.Formula.Contains("="))
                return Json(new { isValid = false, errorMessage = "Formula cannot contain '='." });
            if (req.FormulaHeadName != null && req.Formula != null && req.Formula.Contains(req.FormulaHeadName))
                return Json(new { isValid = false, errorMessage = "Formula cannot contain self reference." });
            var allowedVars = await _db.PayrollHeadMasters.Where(x => x.CompanyId == req.CompanyId && x.LocationId == req.LocationId).Select(h => h.FormulaHeadName).ToListAsync();
            if (_evaluator.TryValidate(req.Formula ?? string.Empty, allowedVars, out var err))
                return Json(new { isValid = true });
            return Json(new { isValid = false, errorMessage = err });
        }

        private async Task LoadDropdowns(int id)
        {
            PayrollHead PayrollHead = await _db.PayrollHeadMasters.Include(c => c.Company).Include(c => c.Location).FirstOrDefaultAsync(x => x.Id == id);
            ViewBag.PayrollHead = PayrollHead;
            ViewBag.PayrollFields = await _db.PayrollHeadMasters.Where(x => x.CompanyId == PayrollHead.CompanyId && x.LocationId == PayrollHead.LocationId).Select(h => h.FormulaHeadName).ToListAsync();
            ViewBag.EmployeeFields = empList;
            int locationId = PayrollHead.LocationId;
            ViewBag.Gender = await _dps.GetLookupNameList("LKP0002");
            ViewBag.EmploymentType = await _dps.GetLookupNameList("LKP0001");
            ViewBag.Category = await _dps.GetCategoryNameList(locationId, "Salary");
            ViewBag.Department = await _dps.GetDepartmentNameList(locationId);
            ViewBag.Designation = await _dps.GetDesignationNameList(locationId, null, true);
            ViewBag.Grade = await _dps.GetGradeNameList(locationId);
            ViewBag.Nationality = await _dps.GetNationalityNameList();
            ViewBag.EmployeeCode = await _db.Employees.Where(x => x.EmployeeCode != "ETempCode" && x.EmploymentDetails != null && x.EmploymentDetails.LocationId == locationId)
                .Select(x => x.EmployeeCode)
                .ToListAsync();
        }

        #endregion
        public class FormulaValidateRequest
        {
            public string? Formula { get; set; }
            public string? FormulaHeadName { get; set; }
            public int? CompanyId { get; set; }
            public int? LocationId { get; set; }
        }

    }
}
