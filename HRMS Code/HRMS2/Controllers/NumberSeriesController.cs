using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Services;
using HRMS2.ViewComponents;
using HRMS2.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGeneration.Utils;
using System.Data;

namespace HRMS2.Controllers
{
    public class NumberSeriesController : BasePageController
    {
        private readonly NumberSeriesCodeGeneratorService _numberSeriesCodeGeneratorService;
        public NumberSeriesController(PermissionHelper permissionHelper,
            HRMSDbContext context,
            NumberSeriesCodeGeneratorService numberSeriesCodeGeneratorService) : base(permissionHelper, context)
        {
            _numberSeriesCodeGeneratorService = numberSeriesCodeGeneratorService;
        }

        // Hard-coded list of modules/fields.
        private static readonly string[] FieldNames =
        {
            "Employee",
            "Bills",
            "Cheques",
            "Asset",
            "JobCode",
            "PO",
            "Quotation",
            "Policy",
            "Designation",
            "PayrollHead",
            "RecruitmentPlan",
            "ResumeBank"
        };

        private static readonly Dictionary<byte, string> DisplayFormats = new()
        {
            { 1, "PreText/PostText/Seq" },
            { 2, "PostText/PreText/Seq" },
            { 3, "Seq/PostText/PreText" },
            { 4, "PreText-PostText-Seq" },
            { 5, "PostText-PreText-Seq" },
            { 6, "Seq-PostText-PreText" },
            { 7, "PreTextSeq" }
        };

        // GET /NumberSeries?companyId=1&locationId=2
        public async Task<IActionResult> Index(int? companyId, int? locationId)
        {
            var pageId = await SetupPagePermissionsAsync("Compensatory");
            if (pageId == Guid.Empty)
                return NotFound("Page not found in database.");

            var isAdmin = IsAdminUser();
            PopulateDropdowns(isAdmin, companyId, locationId);  // Companies, Locations, FieldNames, DisplayFormats

            var vm = new NumberSeriesListViewModel
            {
                SearchCompanyId = companyId,
                SearchLocationId = locationId
            };

            locationId = locationId ?? 0;

            if (companyId.HasValue && locationId.HasValue)
            {
                // Try to find existing master for this Company+Location

                var master = await _context.NumberSeriesMasters
                    .Include(p => p.Company)
                    .FirstOrDefaultAsync(m =>
                        m.Ref_CompanyId == companyId.Value &&
                        m.Ref_LocationId == locationId.Value);


                if (master == null)
                {
                    // No record yet -> prepare a new master
                    master = new NumberSeriesMaster
                    {
                        Ref_CompanyId = companyId.Value,
                        Ref_LocationId = locationId.Value,
                        IsActive = true,
                        NumberSeriesPatterns = new List<NumberSeries>()
                    };
                }
                else
                {
                    master.NumberSeriesPatterns = await _context.NumberSeries
                        .Where(c => c.NumberSeriesMasterId == master.NumberSeriesMasterId)
                        .ToListAsync();
                }

                vm.NumberSeriesMaster = master;
            }
            else
            {
                // No search yet -> just show empty grid (or no grid at all)
                vm.NumberSeriesMaster = new NumberSeriesMaster
                {
                    NumberSeriesPatterns = new List<NumberSeries>()
                };
            }

            return View(vm);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(NumberSeriesListViewModel vm)
        {
            var isAdmin = IsAdminUser();
            if (!ModelState.IsValid)
            {
                PopulateDropdowns(isAdmin, vm.SearchCompanyId, vm.SearchLocationId);
                return View("Index", vm);
            }

            using var tx = await _context.Database.BeginTransactionAsync();

            try
            {
                // --- 1. UPSERT MASTER ---
                var masterFromForm = vm.NumberSeriesMaster;
                NumberSeriesMaster master;

                if (masterFromForm.NumberSeriesMasterId == 0)
                {
                    master = new NumberSeriesMaster
                    {
                        Ref_CompanyId = masterFromForm.Ref_CompanyId,
                        Ref_LocationId = masterFromForm.Ref_LocationId,
                        IsActive = masterFromForm.IsActive,
                        CreatedDate = DateTime.Now,
                        CreatedBy = 1 // TODO: current user id
                    };

                    _context.NumberSeriesMasters.Add(master);
                    await _context.SaveChangesAsync(); // get PK
                }
                else
                {
                    master = await _context.NumberSeriesMasters
                        .FirstOrDefaultAsync(m => m.NumberSeriesMasterId == masterFromForm.NumberSeriesMasterId);

                    if (master == null)
                        return NotFound("Master not found.");

                    master.Ref_CompanyId = masterFromForm.Ref_CompanyId;
                    master.Ref_LocationId = masterFromForm.Ref_LocationId;
                    master.IsActive = masterFromForm.IsActive;
                    master.ModifiedDate = DateTime.Now;
                    master.ModifiedBy = 1; // TODO
                }

                // --- 2. DELETE CHILD ROWS ---
                if (!string.IsNullOrEmpty(vm.DeletedIds))
                {
                    var ids = vm.DeletedIds
                        .Split(",", StringSplitOptions.RemoveEmptyEntries)
                        .Select(int.Parse)
                        .ToList();

                    var toDelete = await _context.NumberSeries
                        .Where(x => ids.Contains(x.NumberSeriesId))
                        .ToListAsync();

                    _context.NumberSeries.RemoveRange(toDelete);
                }

                // --- 3. UPSERT CHILD ROWS ---
                foreach (var row in vm.Items)
                {
                    if (string.IsNullOrWhiteSpace(row.FieldName))
                        continue;


                    if (string.IsNullOrWhiteSpace(row.DisplayFormat))
                    {
                        row.DisplayFormat = ""; // default
                    }

                    if (row.NumberSeriesId == 0)
                    {
                        row.NumberSeriesMasterId = master.NumberSeriesMasterId;
                        row.StartingSeqNo = row.NextSeqNo;
                        row.NextSeqNo = 0;
                        row.CreatedDate = DateTime.Now;
                        row.CreatedBy = 1;
                        _context.NumberSeries.Add(row);
                    }
                    else
                    {
                        var entity = await _context.NumberSeries
                            .FirstOrDefaultAsync(x => x.NumberSeriesId == row.NumberSeriesId);

                        if (entity != null)
                        {
                            entity.FieldName = row.FieldName;
                            entity.FinancialYear = row.FinancialYear;
                            entity.PreText = row.PreText;
                            entity.PostText = row.PostText;

                            // ✅ FIX HERE ALSO
                            entity.DisplayFormat = string.IsNullOrWhiteSpace(row.DisplayFormat) ? "" : row.DisplayFormat;

                            entity.Padding = row.Padding;
                            entity.StartingSeqNo = row.NextSeqNo > 0 ? entity.StartingSeqNo : row.NextSeqNo;
                            entity.NextSeqNo = row.NextSeqNo > 0 ? row.NextSeqNo : 0;
                            entity.IsActive = row.IsActive;
                            entity.ModifiedDate = DateTime.Now;
                            entity.ModifiedBy = 1;
                        }
                    }
                }
                //foreach (var row in vm.Items)
                //{
                //    if (string.IsNullOrWhiteSpace(row.FieldName))
                //        continue;

                //    if (row.NumberSeriesId == 0)
                //    {
                //        // INSERT
                //        row.NumberSeriesMasterId = master.NumberSeriesMasterId;
                //        row.StartingSeqNo = row.NextSeqNo;
                //        row.CreatedDate = DateTime.Now;
                //        row.CreatedBy = 1;
                //        _context.NumberSeries.Add(row);
                //    }
                //    else
                //    {
                //        // UPDATE
                //        var entity = await _context.NumberSeries
                //            .FirstOrDefaultAsync(x => x.NumberSeriesId == row.NumberSeriesId);

                //        if (entity != null)
                //        {
                //            entity.FieldName = row.FieldName;
                //            entity.FinancialYear = row.FinancialYear;
                //            entity.PreText = row.PreText;
                //            entity.PostText = row.PostText;
                //            entity.DisplayFormat = row.DisplayFormat;
                //            entity.Padding = row.Padding;
                //            entity.StartingSeqNo = entity.NextSeqNo > 0 ? entity.StartingSeqNo : entity.NextSeqNo;
                //            entity.NextSeqNo = row.NextSeqNo;
                //            entity.IsActive = row.IsActive;
                //            entity.ModifiedDate = DateTime.Now;
                //            entity.ModifiedBy = 1;
                //        }
                //    }
                //}

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["Success"] = "Number series saved successfully!";

                // Redirect to same Company+Location
                return RedirectToAction("Index", new
                {
                    companyId = master.Ref_CompanyId,
                    locationId = master.Ref_LocationId
                });
            }
            catch
            {
                await tx.RollbackAsync();

                ModelState.AddModelError("", "❌ Data not updated! Something went wrong.");
                PopulateDropdowns(isAdmin, vm.SearchCompanyId, vm.SearchLocationId);
                return View("Index", vm);
            }
        }


        [HttpGet]
        public async Task<IActionResult> GetNextCode(int companyId, int locationId, string fieldName)
        {
            var result = await _numberSeriesCodeGeneratorService.GetNextCodeReadOnlyAsync(
                companyId,
                locationId,
                fieldName,
                DateTime.Now
            );

            return Json(new
            {
                success = result.Success,
                code = result.Code,
                error = result.Error
            });
        }

        private void PopulateDropdowns(bool isAdmin, int? companyId, int? locationId)
        {
            companyId = companyId ?? 0;
            locationId = locationId ?? 0;
            ViewBag.FieldNames = FieldNames;
            ViewBag.DisplayFormats = DisplayFormats;

            // Companies & Locations – adapt to your actual tables
            ViewBag.Companies = _context.CompanyMasters
                .Where(c => c.IsActive && (isAdmin || c.CompanyId == companyId.Value))
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName
                }).ToList();

            ViewBag.Locations = _context.LocationMasters
                .Where(l => l.IsActive && (isAdmin || (locationId.Value <= 0 || l.LocationId == locationId.Value)) && (companyId.Value <= 0 || l.Ref_CompanyId == companyId.Value))
                .Select(l => new SelectListItem
                {
                    Value = l.LocationId.ToString(),
                    Text = l.LocationName
                }).ToList();
        }
        public async Task<(bool Success, string Code, string Error)> GetNextCodeReadOnlyAsync(int companyId, int locationId, string fieldName, DateTime date)
        {
            try
            {
                var conn = _context.Database.GetDbConnection();

                await conn.OpenAsync();

                using var cmd = conn.CreateCommand();
                cmd.CommandText = "usp_GetNextCode_ReadOnly";
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add(new SqlParameter("@CompanyId", companyId));
                cmd.Parameters.Add(new SqlParameter("@LocationId", locationId));
                cmd.Parameters.Add(new SqlParameter("@FieldName", fieldName));
                cmd.Parameters.Add(new SqlParameter("@FinancialYear", date.Year));

                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    return (true, reader["NextCode"].ToString(), null);
                }

                return (false, null, "No code generated");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }
    }
}
