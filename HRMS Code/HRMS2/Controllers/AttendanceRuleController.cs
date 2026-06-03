using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.ViewModels;

public class AttendanceRuleController : Controller
{
    private readonly HRMSDbContext _context;

    public AttendanceRuleController(HRMSDbContext context)
    {
        _context = context;
    }

    // ================= GET ACTION =================
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var model = new AttendanceRuleVM();

            // Get existing rules from database (non-deleted only)
            model.Rows = await _context.AttendanceRule
                .Where(r => !r.IsDeleted)
                .OrderBy(r => r.Id)
                .Select(r => new AttendanceRuleRowVM
                {
                    Id = r.Id,
                    IsIn = r.IsIn,
                    IsOut = r.IsOut,
                    IsHoliday = r.IsHoliday,
                    IsWeekOff = r.IsWeekOff,
                    IsShiftOff = r.IsShiftOff,
                    IsAbsent = r.IsAbsent,
                    IsOD = r.IsOD,
                    IsLeave = r.IsLeave,
                    IsGatePass = r.IsGatePass,

                    IsActive = r.IsActive,
                    Status = r.Status,
                    MaxHours = r.MaxHours,
                    MinHours = r.MinHours,
                    MarkDelete = false
                })
                .ToListAsync();

            // If no rules exist, add one empty row for the user
            if (!model.Rows.Any())
            {
                model.Rows.Add(new AttendanceRuleRowVM
                {
                    IsActive = true,
                    Status = "PRESENT"
                });
            }

            return View(model);
        }
        catch (Exception ex)
        {
            TempData["error"] = $"Error loading rules: {ex.Message}";
            return View(new AttendanceRuleVM());
        }
    }

    // ================= SAVE/UPDATE ACTION =================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(AttendanceRuleVM model)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = "Please correct validation errors";
                return View(model);
            }

            if (model.Rows == null || !model.Rows.Any())
            {
                TempData["error"] = "No rules to save";
                return View(model);
            }

            bool hasChanges = false;
            int insertedCount = 0;
            int updatedCount = 0;
            int deletedCount = 0;

            foreach (var row in model.Rows)
            {
                // Skip rows that are marked for deletion but are new (Id = 0)
                if (row.MarkDelete && row.Id == 0)
                {
                    continue;
                }

                // Handle deletion for existing records
                if (row.MarkDelete && row.Id > 0)
                {
                    var entityToDelete = await _context.AttendanceRule.FindAsync(row.Id);
                    if (entityToDelete != null)
                    {
                        entityToDelete.IsDeleted = true;
                        entityToDelete.ModifiedDate = DateTime.Now;
                        entityToDelete.ModifiedBy = User.Identity?.Name ?? "System";
                        hasChanges = true;
                        deletedCount++;
                    }
                    continue;
                }

                // For INSERT (Id = 0): Skip rows without status
                if (row.Id == 0 && string.IsNullOrWhiteSpace(row.Status))
                {
                    continue;
                }

                // For UPDATE (Id > 0)
                if (row.Id > 0)
                {
                    var existingEntity = await _context.AttendanceRule.FindAsync(row.Id);
                    if (existingEntity != null && !existingEntity.IsDeleted)
                    {
                        // Check if anything actually changed
                        bool hasEntityChanged =
                            existingEntity.IsIn != row.IsIn ||
                            existingEntity.IsOut != row.IsOut ||
                            existingEntity.IsHoliday != row.IsHoliday ||
                            existingEntity.IsWeekOff != row.IsWeekOff ||
                            existingEntity.IsShiftOff != row.IsShiftOff ||
                            existingEntity.IsAbsent != row.IsAbsent ||
existingEntity.IsOD != row.IsOD ||
existingEntity.IsLeave != row.IsLeave ||
existingEntity.IsGatePass != row.IsGatePass ||

                            existingEntity.IsActive != row.IsActive ||
                            existingEntity.Status != (row.Status ?? "") ||
                            existingEntity.MaxHours != row.MaxHours ||
                            existingEntity.MinHours != row.MinHours;

                        if (hasEntityChanged)
                        {
                            existingEntity.IsIn = row.IsIn;
                            existingEntity.IsOut = row.IsOut;
                            existingEntity.IsHoliday = row.IsHoliday;
                            existingEntity.IsWeekOff = row.IsWeekOff;
                            existingEntity.IsShiftOff = row.IsShiftOff;
                            existingEntity.IsAbsent = row.IsAbsent;
                            existingEntity.IsOD = row.IsOD;
                            existingEntity.IsLeave = row.IsLeave;
                            existingEntity.IsGatePass = row.IsGatePass;

                            existingEntity.IsActive = row.IsActive;
                            existingEntity.Status = row.Status ?? "";
                            existingEntity.MaxHours = row.MaxHours;
                            existingEntity.MinHours = row.MinHours;
                            existingEntity.ModifiedDate = DateTime.Now;
                            existingEntity.ModifiedBy = User.Identity?.Name ?? "System";

                            _context.AttendanceRule.Update(existingEntity);
                            hasChanges = true;
                            updatedCount++;
                        }
                    }
                }
                else // INSERT NEW
                {
                    // Only requirement: Status must have value
                    // Checkboxes are OPTIONAL - can all be false
                    var newEntity = new AttendanceRule
                    {
                        IsIn = row.IsIn,
                        IsOut = row.IsOut,
                        IsHoliday = row.IsHoliday,
                        IsWeekOff = row.IsWeekOff,
                        IsShiftOff = row.IsShiftOff,
                        IsAbsent = row.IsAbsent,
                        IsOD = row.IsOD,
                        IsLeave = row.IsLeave,
                        IsGatePass = row.IsGatePass,
                        IsActive = row.IsActive,  // Can be true or false
                        Status = row.Status,
                        MaxHours = row.MaxHours,
                        MinHours = row.MinHours,
                        CreatedDate = DateTime.Now,
                        CreatedBy = User.Identity?.Name ?? "System",
                        IsDeleted = false
                    };

                    await _context.AttendanceRule.AddAsync(newEntity);
                    hasChanges = true;
                    insertedCount++;
                }
            }

            if (hasChanges)
            {
                await _context.SaveChangesAsync();

                // Build success message
                var messageParts = new List<string>();
                if (insertedCount > 0) messageParts.Add($"{insertedCount} new rule(s) added");
                if (updatedCount > 0) messageParts.Add($"{updatedCount} rule(s) updated");
                if (deletedCount > 0) messageParts.Add($"{deletedCount} rule(s) deleted");

                TempData["success"] = "Attendance rules saved successfully! " +
                    (messageParts.Any() ? string.Join(", ", messageParts) : "");
            }
            else
            {
                TempData["info"] = "No changes detected.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException dbEx)
        {
            TempData["error"] = $"Database error: {dbEx.InnerException?.Message ?? dbEx.Message}";
            return View(model);
        }
        catch (Exception ex)
        {
            TempData["error"] = $"Unexpected error: {ex.Message}";
            return View(model);
        }
    }

    // ================= DELETE SINGLE RULE ACTION (for AJAX) =================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var rule = await _context.AttendanceRule.FindAsync(id);
            if (rule == null)
            {
                return Json(new { success = false, message = "Rule not found" });
            }

            rule.IsDeleted = true;
            rule.ModifiedDate = DateTime.Now;
            rule.ModifiedBy = User.Identity?.Name ?? "System";

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Rule deleted successfully" });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    // ================= GET RULE BY ID (for editing) =================
    [HttpGet]
    public async Task<IActionResult> GetRule(int id)
    {
        try
        {
            var rule = await _context.AttendanceRule
                .Where(r => r.Id == id && !r.IsDeleted)
                .Select(r => new AttendanceRuleRowVM
                {
                    Id = r.Id,
                    IsIn = r.IsIn,
                    IsOut = r.IsOut,
                    IsHoliday = r.IsHoliday,
                    IsWeekOff = r.IsWeekOff,
                    IsShiftOff = r.IsShiftOff,
                    IsAbsent = r.IsAbsent,
                    IsOD = r.IsOD,
                    IsLeave = r.IsLeave,
                    IsGatePass = r.IsGatePass,
                    IsActive = r.IsActive,
                    Status = r.Status,
                    MaxHours = r.MaxHours,
                    MinHours = r.MinHours
                })
                .FirstOrDefaultAsync();

            if (rule == null)
            {
                return Json(new { success = false, message = "Rule not found" });
            }

            return Json(new { success = true, data = rule });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    // ================= VALIDATE RULE (for client-side validation) =================
    [HttpPost]
    public IActionResult ValidateRule([FromBody] AttendanceRuleRowVM row)
    {
        if (row == null)
        {
            return Json(new { valid = false, message = "Invalid data" });
        }

        // Only validate status is required
        if (string.IsNullOrWhiteSpace(row.Status))
        {
            return Json(new { valid = false, message = "Status is required" });
        }

        // Validate hours if both are provided
        if (row.MaxHours.HasValue && row.MinHours.HasValue)
        {
            if (row.MaxHours < row.MinHours)
            {
                return Json(new { valid = false, message = "Max hours cannot be less than min hours" });
            }

            if (row.MaxHours < 0 || row.MaxHours > 24)
            {
                return Json(new { valid = false, message = "Max hours must be between 0 and 24" });
            }

            if (row.MinHours < 0 || row.MinHours > 24)
            {
                return Json(new { valid = false, message = "Min hours must be between 0 and 24" });
            }
        }

        // Check if status already exists (for new records)
        if (row.Id == 0)
        {
            bool statusExists = _context.AttendanceRule
                .Any(r => !r.IsDeleted && r.Status.ToUpper() == row.Status.ToUpper());

            if (statusExists)
            {
                return Json(new { valid = false, message = $"Status '{row.Status}' already exists" });
            }
        }

        return Json(new { valid = true });
    }

    // ================= BULK DELETE ACTION =================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkDelete([FromBody] int[] ids)
    {
        try
        {
            if (ids == null || ids.Length == 0)
            {
                return Json(new { success = false, message = "No rules selected for deletion" });
            }

            var rulesToDelete = await _context.AttendanceRule
                .Where(r => ids.Contains(r.Id) && !r.IsDeleted)
                .ToListAsync();

            if (!rulesToDelete.Any())
            {
                return Json(new { success = false, message = "No valid rules found for deletion" });
            }

            foreach (var rule in rulesToDelete)
            {
                rule.IsDeleted = true;
                rule.ModifiedDate = DateTime.Now;
                rule.ModifiedBy = User.Identity?.Name ?? "System";
            }

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = $"{rulesToDelete.Count} rule(s) deleted successfully"
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    // ================= TOGGLE ACTIVE STATUS =================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        try
        {
            var rule = await _context.AttendanceRule.FindAsync(id);
            if (rule == null || rule.IsDeleted)
            {
                return Json(new { success = false, message = "Rule not found" });
            }

            rule.IsActive = !rule.IsActive;
            rule.ModifiedDate = DateTime.Now;
            rule.ModifiedBy = User.Identity?.Name ?? "System";

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = $"Rule {(rule.IsActive ? "activated" : "deactivated")} successfully",
                isActive = rule.IsActive
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    // ================= GET ALL ACTIVE RULES (for dropdowns) =================
    [HttpGet]
    public async Task<IActionResult> GetActiveRules()
    {
        try
        {
            var rules = await _context.AttendanceRule
                .Where(r => r.IsActive && !r.IsDeleted)
                .OrderBy(r => r.Status)
                .Select(r => new
                {
                    r.Id,
                    r.Status,
                    r.IsIn,
                    r.IsOut,
                    r.IsHoliday,
                    r.IsWeekOff,
                    r.IsShiftOff,
                    r.IsAbsent,
                    r.IsOD,
                    r.IsLeave,
                    r.IsGatePass,
                    r.MaxHours,
                    r.MinHours
                })
                .ToListAsync();

            return Json(new { success = true, data = rules });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duplicate(int id)
    {
        try
        {
            var originalRule = await _context.AttendanceRule.FindAsync(id);
            if (originalRule == null || originalRule.IsDeleted)
            {
                return Json(new { success = false, message = "Rule not found" });
            }

            var newRule = new AttendanceRule
            {
                IsIn = originalRule.IsIn,
                IsOut = originalRule.IsOut,
                IsHoliday = originalRule.IsHoliday,
                IsWeekOff = originalRule.IsWeekOff,
                IsShiftOff = originalRule.IsShiftOff,
                IsAbsent = originalRule.IsAbsent,
                IsOD = originalRule.IsOD,
                IsLeave = originalRule.IsLeave,
                IsGatePass = originalRule.IsGatePass,

                IsActive = originalRule.IsActive,
                Status = $"{originalRule.Status} - Copy",
                MaxHours = originalRule.MaxHours,
                MinHours = originalRule.MinHours,
                CreatedDate = DateTime.Now,
                CreatedBy = User.Identity?.Name ?? "System",
                IsDeleted = false
            };

            await _context.AttendanceRule.AddAsync(newRule);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Rule duplicated successfully",
                newId = newRule.Id
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Export()
    {
        try
        {
            var rules = await _context.AttendanceRule
                .Where(r => !r.IsDeleted)
                .OrderBy(r => r.Id)
                .Select(r => new
                {
                    r.Id,
                    r.Status,
                    IN = r.IsIn ? "Yes" : "No",
                    OUT = r.IsOut ? "Yes" : "No",
                    Holiday = r.IsHoliday ? "Yes" : "No",
                    WeekOff = r.IsWeekOff ? "Yes" : "No",
                    ShiftOff = r.IsShiftOff ? "Yes" : "No",
                    r.IsAbsent,
                    r.IsOD,
                    r.IsLeave,
                    r.IsGatePass,

                    Active = r.IsActive ? "Yes" : "No",
                    r.MaxHours,
                    r.MinHours,
                    Created = r.CreatedDate.ToString("yyyy-MM-dd"),
                    CreatedBy = r.CreatedBy,
                    LastModified = r.ModifiedDate.HasValue ? r.ModifiedDate.Value.ToString("yyyy-MM-dd") : "Never"
                })
                .ToListAsync();

            return Json(new { success = true, data = rules });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import([FromBody] List<AttendanceRuleRowVM> rulesToImport)
    {
        try
        {
            if (rulesToImport == null || !rulesToImport.Any())
            {
                return Json(new { success = false, message = "No data to import" });
            }

            int importedCount = 0;
            int skippedCount = 0;
            var errors = new List<string>();

            foreach (var row in rulesToImport)
            {

                if (string.IsNullOrWhiteSpace(row.Status))
                {
                    errors.Add($"Row {rulesToImport.IndexOf(row) + 1}: Status is required");
                    skippedCount++;
                    continue;
                }

                bool statusExists = await _context.AttendanceRule
                    .AnyAsync(r => !r.IsDeleted && r.Status.ToUpper() == row.Status.ToUpper());

                if (statusExists)
                {
                    errors.Add($"Row {rulesToImport.IndexOf(row) + 1}: Status '{row.Status}' already exists");
                    skippedCount++;
                    continue;
                }


                var newRule = new AttendanceRule
                {
                    IsIn = row.IsIn,
                    IsOut = row.IsOut,
                    IsHoliday = row.IsHoliday,
                    IsWeekOff = row.IsWeekOff,
                    IsShiftOff = row.IsShiftOff,
                    IsAbsent = row.IsAbsent,
                    IsOD = row.IsOD,
                    IsLeave = row.IsLeave,
                    IsGatePass = row.IsGatePass,

                    IsActive = row.IsActive,
                    Status = row.Status,
                    MaxHours = row.MaxHours,
                    MinHours = row.MinHours,
                    CreatedDate = DateTime.Now,
                    CreatedBy = User.Identity?.Name ?? "System",
                    IsDeleted = false
                };

                await _context.AttendanceRule.AddAsync(newRule);
                importedCount++;
            }

            if (importedCount > 0)
            {
                await _context.SaveChangesAsync();
            }

            var result = new
            {
                success = true,
                imported = importedCount,
                skipped = skippedCount,
                errors = errors.Take(10).ToList()
            };

            return Json(result);
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }
}