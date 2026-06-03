using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HRMS2.Data;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;

public class MasterCopyController : Controller
{
    private readonly HRMSDbContext _context;

    public MasterCopyController(HRMSDbContext context)
    {
        _context = context;
    }

    // =====================================================
    // GET METHOD
    // =====================================================
    [HttpGet]
    public IActionResult Index()
    {
        ViewBag.Companies = _context.CompanyMasters
            .Select(x => new SelectListItem
            {
                Value = x.CompanyId.ToString(),
                Text = x.CompanyName
            }).ToList();

        ViewBag.Locations = _context.LocationMasters
            .Select(x => new SelectListItem
            {
                Value = x.LocationId.ToString(),
                Text = x.LocationName
            }).ToList();

        // 🔥 Show only tables having Company/Location columns
        ViewBag.MasterList = _context.Model
            .GetEntityTypes()
            .Where(t =>
            {
                var props = t.ClrType.GetProperties();
                bool hasCompany = props.Any(p =>
                    p.Name == "CompanyId" ||
                    p.Name == "Ref_CompanyId");

                bool hasLocation = props.Any(p =>
                    p.Name == "LocationId" ||
                    p.Name == "Ref_LocationId");

                return hasCompany && hasLocation;
            })
            .Select(t => t.ClrType.Name)
            .ToList();

        return View();
    }
  

    [HttpPost]
    public async Task<IActionResult> Index(
    string masterName,
    int fromCompanyId,
    int fromLocationId,
    int toCompanyId,
    int toLocationId)
    {
        if (string.IsNullOrEmpty(masterName))
        {
            TempData["Error"] = "Please select master.";
            return RedirectToAction("Index");
        }

        if (fromCompanyId == toCompanyId &&
            fromLocationId == toLocationId)
        {
            TempData["Error"] = "From and To Company/Location cannot be same.";
            return RedirectToAction("Index");
        }

        var entityType = _context.Model
            .GetEntityTypes()
            .FirstOrDefault(t => t.ClrType.Name == masterName);

        if (entityType == null)
        {
            TempData["Error"] = "Invalid Master Selected.";
            return RedirectToAction("Index");
        }

        var clrType = entityType.ClrType;

        var companyProp = clrType.GetProperty("CompanyId")
                         ?? clrType.GetProperty("Ref_CompanyId");

        var locationProp = clrType.GetProperty("LocationId")
                          ?? clrType.GetProperty("Ref_LocationId");

        if (companyProp == null || locationProp == null)
        {
            TempData["Error"] = "Company/Location fields not found.";
            return RedirectToAction("Index");
        }

        var primaryKey = entityType.FindPrimaryKey()
            ?.Properties.FirstOrDefault()?.Name;

        if (primaryKey == null)
        {
            TempData["Error"] = "Primary key not found.";
            return RedirectToAction("Index");
        }

        var codeProp = clrType.GetProperties()
            .FirstOrDefault(p =>
                p.Name.EndsWith("Code") &&
                p.PropertyType == typeof(string));

        var method = typeof(DbContext)
            .GetMethod("Set", Type.EmptyTypes)
            .MakeGenericMethod(clrType);

        var dbSet = method.Invoke(_context, null);

        var list = ((IEnumerable)dbSet)
            .Cast<object>()
            .ToList();

        // ===============================
        // SOURCE DATA
        // ===============================
        var sourceData = list
            .Where(e =>
                Convert.ToInt32(companyProp.GetValue(e)) == fromCompanyId &&
                Convert.ToInt32(locationProp.GetValue(e)) == fromLocationId)
            .ToList();

        if (!sourceData.Any())
        {
            TempData["Error"] = "No data found for selected From Company & Location.";
            return RedirectToAction("Index");
        }

        // ======================================
        // 🔥 GLOBAL UNIQUE CODE GENERATION
        // ======================================

        int nextNumber = 1;
        string codePrefix = "";
        int numberLength = 3;

        if (codeProp != null)
        {
            // Get ALL codes (no company/location filter)
            var allCodes = list
                .Select(e => codeProp.GetValue(e)?.ToString())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .ToList();

            if (allCodes.Any())
            {
                int maxNumber = 0;

                foreach (var code in allCodes)
                {
                    var prefixPart = new string(code.TakeWhile(c => !char.IsDigit(c)).ToArray());
                    var numberPart = new string(code.SkipWhile(c => !char.IsDigit(c)).ToArray());

                    if (int.TryParse(numberPart, out int num))
                    {
                        if (num > maxNumber)
                        {
                            maxNumber = num;
                            codePrefix = prefixPart;
                            numberLength = numberPart.Length;
                        }
                    }
                }

                nextNumber = maxNumber + 1;
            }
            else
            {
                // Table empty → derive prefix from source
                var firstSourceCode = sourceData
                    .Select(e => codeProp.GetValue(e)?.ToString())
                    .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));

                if (!string.IsNullOrEmpty(firstSourceCode))
                {
                    codePrefix = new string(firstSourceCode.TakeWhile(c => !char.IsDigit(c)).ToArray());
                    var numberPart = new string(firstSourceCode.SkipWhile(c => !char.IsDigit(c)).ToArray());

                    if (!string.IsNullOrEmpty(numberPart))
                        numberLength = numberPart.Length;
                }

                nextNumber = 1;
            }
        }

        // ======================================
        // COPY DATA
        // ======================================

        int insertedCount = 0;

        foreach (var item in sourceData)
        {
            var newEntity = Activator.CreateInstance(clrType);

            foreach (var prop in clrType.GetProperties())
            {
                if (!prop.CanWrite)
                    continue;

                if (prop.Name == primaryKey)
                    continue;

                if (prop.Name == companyProp.Name)
                {
                    prop.SetValue(newEntity, toCompanyId);
                }
                else if (prop.Name == locationProp.Name)
                {
                    prop.SetValue(newEntity, toLocationId);
                }
                else if (codeProp != null && prop.Name == codeProp.Name)
                {
                    string newCode = $"{codePrefix}{nextNumber.ToString().PadLeft(numberLength, '0')}";
                    prop.SetValue(newEntity, newCode);
                    nextNumber++;
                }
                else
                {
                    prop.SetValue(newEntity, prop.GetValue(item));
                }
            }

            _context.Add(newEntity);
            insertedCount++;
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = $"{insertedCount} record(s) copied successfully!";
        return RedirectToAction("Index");
    }


}
