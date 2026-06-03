using System.Security.Claims;
using System.Text.RegularExpressions;
using HRMS2.Data;
using HRMS2.Models;
using HRMS2.Models.DTO;
using HRMS2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OfficeOpenXml;
using OfficeOpenXml.DataValidation;


namespace HRMS2.Controllers
{
    public class EmployeesImportController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly NumberSeriesCodeGeneratorService _numberSeriesCodeGeneratorService;
        private readonly IMemoryCache _cache;
        private readonly IDropdownService _dps;
        public EmployeesImportController(HRMSDbContext db, NumberSeriesCodeGeneratorService numberSeriesCodeGeneratorService, IMemoryCache cache, IDropdownService dps)
        {
            _db = db;
            _numberSeriesCodeGeneratorService = numberSeriesCodeGeneratorService;
            _cache = cache;
            _dps = dps;
        }
        #region Import Data
        public async Task<IActionResult> Index()
        {
            ViewBag.Companies = await _dps.GetCompanySelectList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ImportData(int CompanyId, int LocationId, IFormFile file_input)
        {
            if (file_input == null || file_input.Length == 0)
                return BadRequest("Excel file is required.");

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var errorEntries = new List<ImportErrorDTO>();
            var employeesToInsert = new List<Employee>();

            using var transaction = await _db.Database.BeginTransactionAsync();

            try
            {
                int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value ?? "0");
                using var stream = file_input.OpenReadStream();
                using var package = new ExcelPackage(stream);

                var worksheet = package.Workbook.Worksheets["EmployeeData"];
                if (worksheet == null)
                    return BadRequest("EmployeeData sheet not found.");

                int rowCount = worksheet.Dimension.End.Row;

                // 🔹 Lookups
                var dept = _db.DepartmentMasters
                    .Where(d => d.Ref_LocationId == LocationId && d.IsActive)
                    .ToDictionary(d => d.DepartmentName, d => d.DepartmentId);

                var desg = _db.DesignationMasters
                    .Where(d => d.Ref_LocationId == LocationId && d.IsActive)
                    .ToDictionary(d => d.DesignationName, d => d.DesigId);

                var empCat = _db.CategoryMasters
                    .Where(e => e.Ref_LocationId == LocationId && e.IsActive)
                    .ToDictionary(e => e.CategoryName, e => e.CategoryId);

                var grade = _db.GradeMasters
                    .Where(g => g.Ref_LocationId == LocationId && g.IsActive)
                    .ToDictionary(g => g.GradeName, g => g.GradeId);

                var empCodes = _db.Employees
                    .Where(x => x.Status == "Active" && x.EmployeeCode != "ETempCode")
                    .ToDictionary(e => e.EmployeeCode!, e => e.Id);

                // 🔹 Start from row 2 (after header)

                for (int row = 2; row <= rowCount; row++)
                {
                    // skip completely empty rows
                    if (worksheet.Cells[row, 1].Value == null)
                        continue;

                    int rowNumber = row;

                    string DepartmentName = worksheet.Cells[row, 31].Text; // AE
                    string DesignationName = worksheet.Cells[row, 32].Text; // AF
                    string EmployeeCategory = worksheet.Cells[row, 34].Text; // AH
                    string SalaryCategory = worksheet.Cells[row, 35].Text; // AI
                    string GradeName = worksheet.Cells[row, 36].Text; // AJ
                    string ReportingManagerCode = worksheet.Cells[row, 37].Text; // AK
                    string HODCode = worksheet.Cells[row, 38].Text; // AL

                    if (string.IsNullOrWhiteSpace(DepartmentName) || !dept.ContainsKey(DepartmentName))
                    {
                        errorEntries.Add(new("Department", rowNumber, "Invalid or missing Department"));
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(DesignationName) || !desg.ContainsKey(DesignationName))
                    {
                        errorEntries.Add(new("Designation", rowNumber, "Invalid or missing Designation"));
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(EmployeeCategory) && !empCat.ContainsKey(EmployeeCategory))
                    {
                        errorEntries.Add(new("Employee Category", rowNumber, "Invalid Employee Category"));
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(SalaryCategory) && !empCat.ContainsKey(SalaryCategory))
                    {
                        errorEntries.Add(new("Salary Category", rowNumber, "Invalid Salary Category"));
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(GradeName) && !grade.ContainsKey(GradeName))
                    {
                        errorEntries.Add(new("Grade", rowNumber, "Invalid Grade"));
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(ReportingManagerCode) && !empCodes.ContainsKey(ReportingManagerCode))
                    {
                        errorEntries.Add(new("Reporting Manager", rowNumber, "Invalid Reporting Manager"));
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(HODCode) && !empCodes.ContainsKey(HODCode))
                    {
                        errorEntries.Add(new("HOD", rowNumber, "Invalid HOD"));
                        continue;
                    }

                    // 🔹 Build Employee
                    var employee = new Employee
                    {
                        FirstName = worksheet.Cells[row, 1].Text,
                        MiddleName = worksheet.Cells[row, 2].Text,
                        LastName = worksheet.Cells[row, 3].Text,
                        DateOfBirth = DateTime.TryParse(worksheet.Cells[row, 4].Text, out var dob) ? DateOnly.FromDateTime(dob) : DateOnly.FromDateTime(DateTime.Now),
                        Gender = worksheet.Cells[row, 5].Text,
                        BloodGroup = worksheet.Cells[row, 6].Text,
                        MaritalStatus = worksheet.Cells[row, 7].Text,
                        AnniversaryDate = worksheet.Cells[row, 8].Value == null ? null
                            : DateOnly.FromDateTime(worksheet.Cells[row, 8].GetValue<DateTime>()
                        ),
                        Religion = worksheet.Cells[row, 9].Text,
                        Nationality = worksheet.Cells[row, 10].Text,
                        Height = decimal.TryParse(worksheet.Cells[row, 11].Text, out var height) ? height : 0,
                        Weight = decimal.TryParse(worksheet.Cells[row, 12].Text, out var weight) ? weight : 0,
                        GovernmentIdType = worksheet.Cells[row, 13].Text,
                        GovernmentIdNumber = worksheet.Cells[row, 14].Text,
                        CurrentAddress = new Address
                        {
                            AddressLine = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 15].Text) ? worksheet.Cells[row, 15].Text : null,
                            Country = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 16].Text) ? worksheet.Cells[row, 16].Text : null,
                            State = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 17].Text) ? worksheet.Cells[row, 17].Text : null,
                            City = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 18].Text) ? worksheet.Cells[row, 18].Text : null,
                            PinCode = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 19].Text) ? worksheet.Cells[row, 19].Text : null
                        },
                        PermanentAddress = new Address
                        {
                            AddressLine = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 20].Text) ? worksheet.Cells[row, 20].Text : null,
                            Country = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 21].Text) ? worksheet.Cells[row, 21].Text : null,
                            State = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 22].Text) ? worksheet.Cells[row, 22].Text : null,
                            City = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 23].Text) ? worksheet.Cells[row, 23].Text : null,
                            PinCode = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 24].Text) ? worksheet.Cells[row, 24].Text : null
                        },
                        CountryCode = worksheet.Cells[row, 25].Text,
                        ContactNumber = long.TryParse(worksheet.Cells[row, 26].Text, out var contact) ? contact : 0,
                        AlternateContactNumber = long.TryParse(worksheet.Cells[row, 27].Text, out var altContact) ? altContact : null,
                        PersonalEmail = worksheet.Cells[row, 28].Text,
                        WorkEmail = worksheet.Cells[row, 29].Text,
                        Status = worksheet.Cells[row, 30].Text,

                        EmploymentDetails = new EmploymentDetails
                        {
                            CompanyId = CompanyId,
                            LocationId = LocationId,
                            DepartmentId = dept[DepartmentName],
                            DesignationId = desg[DesignationName],
                            EmploymentType = worksheet.Cells[row, 33].Text,
                            EmployeeCategoryId = !string.IsNullOrWhiteSpace(EmployeeCategory) ? empCat[EmployeeCategory] : null,
                            SalaryCategoryId = !string.IsNullOrWhiteSpace(SalaryCategory) ? empCat[SalaryCategory] : null,
                            GradeId = !string.IsNullOrWhiteSpace(GradeName) ? grade[GradeName] : null,
                            ReportingManagerId = !string.IsNullOrWhiteSpace(ReportingManagerCode) ? empCodes[ReportingManagerCode] : null,
                            HODId = !string.IsNullOrWhiteSpace(HODCode) ? empCodes[HODCode] : null,
                            DateOfJoining = worksheet.Cells[row, 39].Value == null ? null
                                : DateOnly.FromDateTime(worksheet.Cells[row, 39].GetValue<DateTime>()
                            ),
                            ConfirmationDate = worksheet.Cells[row, 40].Value == null ? null
                                : DateOnly.FromDateTime(worksheet.Cells[row, 40].GetValue<DateTime>()
                            ),
                            ProbationPeriod = worksheet.Cells[row, 41].Value == null ? null : worksheet.Cells[row, 41].GetValue<int?>(),
                            ResignationDate = worksheet.Cells[row, 42].Value == null ? null
                                : DateOnly.FromDateTime(worksheet.Cells[row, 42].GetValue<DateTime>()
                            ),
                            LastWorkingDate = worksheet.Cells[row, 43].Value == null ? null
                                : DateOnly.FromDateTime(worksheet.Cells[row, 43].GetValue<DateTime>()
                            )
                        },

                        EmergencyContacts = new EmployeeEmergencyContactDetails
                        {

                            ContactName = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 44].Text) ? worksheet.Cells[row, 44].Text : null,
                            Relationship = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 45].Text) ? worksheet.Cells[row, 45].Text : null,
                            CountryCode = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 46].Text) ? worksheet.Cells[row, 46].Text : null,
                            ContactNumber = long.TryParse(worksheet.Cells[row, 47].Text, out var ec) ? ec : 0,
                            AlternateContactNumber = long.TryParse(worksheet.Cells[row, 48].Text, out var aec) ? aec : null,
                            EmailAddress = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 49].Text) ? worksheet.Cells[row, 49].Text : null
                        },

                        BankDetails = new EmployeeBankDetails
                        {
                            BankName = worksheet.Cells[row, 50].Text,
                            AccountNumber = worksheet.Cells[row, 51].Text,
                            BranchName = !string.IsNullOrWhiteSpace(worksheet.Cells[row, 52].Text) ? worksheet.Cells[row, 52].Text : null,
                            BankCodeType = worksheet.Cells[row, 53].Text,
                            BankCode = worksheet.Cells[row, 54].Text,
                            ESICNumber = worksheet.Cells[row, 55].Text,
                            UANNumber = worksheet.Cells[row, 56].Text,
                            PFNumber = worksheet.Cells[row, 57].Text
                        },
                        CreatedBy = userId,
                        CreatedDate = DateTime.Now,
                        ModifiedBy = userId,
                        ModifiedDate = DateTime.Now
                    };

                    employeesToInsert.Add(employee);
                }
                if (employeesToInsert.Any())
                {
                    //EmployeeCode Generation Setup
                    var baseCode = await _numberSeriesCodeGeneratorService.GetNextCodeReadOnlyAsync(CompanyId, LocationId, "Employee", DateTime.Now);
                    if (!baseCode.Success)
                    {
                        return StatusCode(500, "Number Series Not Found!!");
                    }
                    string code = baseCode.Code;
                    var matches = Regex.Matches(code, @"\d+");
                    if (matches.Count == 0)
                        throw new Exception($"Invalid EmployeeCode format: {code}");

                    var sequenceMatch = matches
                        .Cast<Match>()
                        .OrderByDescending(m => m.Length)
                        .ThenByDescending(m => m.Index)
                        .First();

                    string prefix = code.Substring(0, sequenceMatch.Index);
                    string numberPart = sequenceMatch.Value;
                    string suffix = code.Substring(sequenceMatch.Index + sequenceMatch.Length);

                    int startNumber = int.Parse(numberPart);
                    int numberLength = numberPart.Length;

                    var newCode = $"{prefix}{(startNumber + employeesToInsert.Count - 1).ToString().PadLeft(numberLength, '0')}{suffix}";
                    var seqResult = await _numberSeriesCodeGeneratorService.UpdateNumberSeriesSequenceAsync(baseCode.NumberSeriesId, newCode);
                    for (int i = 0; i < employeesToInsert.Count; i++)
                    {
                        int next = startNumber + i;

                        employeesToInsert[i].EmployeeCode = $"{prefix}{next.ToString().PadLeft(numberLength, '0')}{suffix}";
                    }
                    var empcount = _db.Employees.Where(x => x.Status == "Active").Count();
                    var applowed = _db.ApplicationLicenses.FirstOrDefault(x => x.IsActive)?.NumberOfUsers;
                    if (empcount < applowed)
                    {
                        var diff = applowed - empcount;
                        if (employeesToInsert.Count > diff)
                        {
                            TempData["ErrorMessage"] = $"User limit exceeded by {employeesToInsert.Count - diff} users. Contact VTS Team!!";
                            return RedirectToAction(nameof(Index), "Employees");
                        }
                        else
                        {
                            await _db.Employees.AddRangeAsync(employeesToInsert);
                            await _db.SaveChangesAsync();
                        }
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "User limit exceeded. Contact VTS Team!!";
                        return RedirectToAction(nameof(Index), "Employees");
                    }
                }
                var graceList = new List<GracePeriod>();

                foreach (var emp in employeesToInsert)
                {
                    graceList.Add(new GracePeriod
                    {
                        EmployeeId = emp.Id
                    });
                }

                await _db.GracePeriods.AddRangeAsync(graceList);
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
            if (errorEntries.Count == 0)
            {
                TempData["SuccessMessage"] = "Employee Data Imported Successfully.";
                return RedirectToAction("Index", "Employees");
            }
            return Ok(new
            {
                Imported = employeesToInsert.Count,
                Failed = errorEntries.Count,
                Errors = errorEntries
            });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadTemplate(int CompanyId, int LocationId)
        {
            return await DownloadEmployeeExcelTemplate(CompanyId, LocationId);

        }

        [HttpGet]
        private async Task<IActionResult> DownloadEmployeeExcelTemplate(int CompanyId, int LocationId)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var package = new ExcelPackage();

            var employeeSheet = package.Workbook.Worksheets.Add("EmployeeData");
            var masterSheet = package.Workbook.Worksheets.Add("Masters");

            int maxRows = 1000;

            #region === HEADERS ===

            string[] headers =
            {
                "FirstName*", "MiddleName", "LastName", "DateOfBirth*",
                "Gender*", "BloodGroup", "MaritalStatus", "AnniversaryDate",
                "Religion", "Nationality*", "Height", "Weight",
                "GovernmentIdType*", "GovernmentIdNumber*",

                "CurrentAddress_AddressLine", "CurrentAddress_Country",
                "CurrentAddress_State", "CurrentAddress_City", "CurrentAddress_PinCode",

                "PermanentAddress_AddressLine", "PermanentAddress_Country",
                "PermanentAddress_State", "PermanentAddress_City", "PermanentAddress_PinCode",

                "CountryCode*", "ContactNumber*", "AlternateContactNumber",
                "PersonalEmail", "WorkEmail", "Status*",

                "Department*", "Designation*",

                "EmploymentType*", "EmployeeCategory", "SalaryCategory", "Grade",
                "ReportingManagerCode", "HODCode",
                "DateOfJoining", "ConfirmationDate", "ProbationPeriod",
                "ResignationDate", "LastWorkingDate",

                "Emergency_ContactName", "Emergency_Relationship",
                "Emergency_CountryCode", "Emergency_ContactNumber",
                "Emergency_AlternateContactNumber", "Emergency_EmailAddress",

                "BankName*", "AccountNumber*", "BranchName",
                "BankCodeType*", "BankCode*",
                "ESICNumber", "UANNumber", "PFNumber"
            };
            int i = 0;
            for (i = 0; i < headers.Length; i++)
            {
                var cell = employeeSheet.Cells[1, i + 1];
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;

                if (headers[i].EndsWith("*"))
                    cell.Style.Font.Color.SetColor(System.Drawing.Color.Red);
            }

            #endregion

            var data = await GetCachedLookups(CompanyId, LocationId);
            #region === MASTER DATA ===


            //Gender
            masterSheet.Cells["A1"].Value = "Gender";
            var temp = data.Gender;
            var count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"A{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"E2:E{maxRows}")
               .Formula.ExcelFormula = $"Masters!$A$2:$A${i + 2}";

            //Blood Group
            masterSheet.Cells["B1"].Value = "BloodGroup";
            temp = data.BloodGroup;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"B{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"F2:F{maxRows}")
               .Formula.ExcelFormula = $"Masters!$B$2:$B${i + 2}";

            //Martial Status
            masterSheet.Cells["C1"].Value = "MartialStatus";
            temp = data.MaritalStatus;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"C{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"G2:G{maxRows}")
               .Formula.ExcelFormula = $"Masters!$C$2:$C${i + 2}";

            //Nationality
            masterSheet.Cells["D1"].Value = "Nationality";
            temp = data.Nationality;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"D{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"J2:J{maxRows}")
               .Formula.ExcelFormula = $"Masters!$D$2:$D${i + 2}";

            //GovernmentIdType
            masterSheet.Cells["E1"].Value = "GovernmentIdType";
            temp = data.GovernmentIdType;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"E{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt1 = employeeSheet.DataValidations.AddListValidation($"M2:M{maxRows}");
                dt1.Formula.ExcelFormula = $"Masters!$E$2:$E${i + 2}";
                dt1.ShowErrorMessage = true;
                dt1.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt1.ErrorTitle = "Invalid Selection";
                dt1.Error = "Please select a value from the dropdown list only";
            }

            //Current Address Country
            masterSheet.Cells["F1"].Value = "CurrentAddress_Country";
            temp = data.Country;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"F{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"P2:P{maxRows}")
               .Formula.ExcelFormula = $"Masters!$F$2:$F${i + 2}";

            //Permanent Address Country
            masterSheet.Cells["I1"].Value = "PermanentAddress_Country";
            temp = data.Country;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"I{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"U2:U{maxRows}")
               .Formula.ExcelFormula = $"Masters!$I$2:$I${i + 2}";

            //Country Code
            masterSheet.Cells["L1"].Value = "CountryCode";
            temp = data.CountryCode;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"L{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"Y2:Y{maxRows}")
               .Formula.ExcelFormula = $"Masters!$L$2:$L${i + 2}";

            //Status
            masterSheet.Cells["M1"].Value = "Status";
            masterSheet.Cells["M2"].Value = "Active";
            masterSheet.Cells["M3"].Value = "Inactive";
            masterSheet.Cells["M4"].Value = "Terminated";
            masterSheet.Cells["M5"].Value = "Retired";
            masterSheet.Cells["M6"].Value = "Rejoined";
            employeeSheet.DataValidations.AddListValidation($"AD2:AD{maxRows}")
                .Formula.ExcelFormula = "Masters!$M$2:$M$6";

            //Department
            masterSheet.Cells["N1"].Value = "Department";
            temp = data.Department;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"N{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt2 = employeeSheet.DataValidations.AddListValidation($"AE2:AE{maxRows}");
                dt2.Formula.ExcelFormula = $"Masters!$N$2:$N${i + 2}";
                dt2.AllowBlank = true;                // optional fields
                dt2.ShowErrorMessage = true;
                dt2.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt2.ErrorTitle = "Invalid Selection";
                dt2.Error = "Please select a value from the dropdown list only";
            }

            //Designation
            masterSheet.Cells["O1"].Value = "Designation";
            temp = data.Designation;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"O{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt3 = employeeSheet.DataValidations.AddListValidation($"AF2:AF{maxRows}");
                dt3.Formula.ExcelFormula = $"Masters!$O$2:$O${i + 2}";
                dt3.AllowBlank = true;                // optional fields
                dt3.ShowErrorMessage = true;
                dt3.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt3.ErrorTitle = "Invalid Selection";
                dt3.Error = "Please select a value from the dropdown list only";
            }

            //Employment Type
            masterSheet.Cells["P1"].Value = "EmploymentType";
            temp = data.EmploymentType;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"P{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"AG2:AG{maxRows}")
               .Formula.ExcelFormula = $"Masters!$P$2:$P${i + 2}";

            //Employee Category
            masterSheet.Cells["Q1"].Value = "EmployeeCategory";
            temp = data.EmployeeCategory;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"Q{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt4 = employeeSheet.DataValidations.AddListValidation($"AH2:AH{maxRows}");
                dt4.Formula.ExcelFormula = $"Masters!$Q$2:$Q${i + 2}";
                dt4.AllowBlank = true;                // optional fields
                dt4.ShowErrorMessage = true;
                dt4.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt4.ErrorTitle = "Invalid Selection";
                dt4.Error = "Please select a value from the dropdown list only";
            }

            //Salary Category
            masterSheet.Cells["R1"].Value = "SalaryCategory";
            temp = data.SalaryCategory;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"R{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt5 = employeeSheet.DataValidations.AddListValidation($"AI2:AI{maxRows}");
                dt5.Formula.ExcelFormula = $"Masters!$R$2:$R${i + 2}";
                dt5.AllowBlank = true;                // optional fields
                dt5.ShowErrorMessage = true;
                dt5.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt5.ErrorTitle = "Invalid Selection";
                dt5.Error = "Please select a value from the dropdown list only";
            }

            //Grade
            masterSheet.Cells["S1"].Value = "Grade";
            temp = data.Grade;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"S{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt6 = employeeSheet.DataValidations.AddListValidation($"AJ2:AJ{maxRows}");
                dt6.Formula.ExcelFormula = $"Masters!$S$2:$S${i + 2}";
                dt6.AllowBlank = true;                // optional fields
                dt6.ShowErrorMessage = true;
                dt6.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt6.ErrorTitle = "Invalid Selection";
                dt6.Error = "Please select a value from the dropdown list only";
            }

            //Reporting Manager
            masterSheet.Cells["T1"].Value = "Grade";
            temp = data.EmpList;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"T{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt7 = employeeSheet.DataValidations.AddListValidation($"AK2:AK{maxRows}");
                dt7.Formula.ExcelFormula = $"Masters!$T$2:$T${i + 2}";
                dt7.AllowBlank = true;
                dt7.ShowErrorMessage = true;
                dt7.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt7.ErrorTitle = "Invalid Selection";
                dt7.Error = "Please select a value from the dropdown list only";
            }

            //HOD
            masterSheet.Cells["U1"].Value = "Grade";
            temp = data.EmpList;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"U{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt7 = employeeSheet.DataValidations.AddListValidation($"AL2:AL{maxRows}");
                dt7.Formula.ExcelFormula = $"Masters!$U$2:$U${i + 2}";
                dt7.AllowBlank = true;
                dt7.ShowErrorMessage = true;
                dt7.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt7.ErrorTitle = "Invalid Selection";
                dt7.Error = "Please select a value from the dropdown list only";
            }

            //Emergency Relationship
            masterSheet.Cells["V1"].Value = "Emergency_Relationship";
            temp = data.Relation;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"V{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"AS2:AS{maxRows}")
               .Formula.ExcelFormula = $"Masters!$V$2:$V${i + 2}";

            //Emergency Country Code
            masterSheet.Cells["W1"].Value = "Emergency_CountryCode";
            temp = data.CountryCode;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"W{i + 2}"].Value = temp[i];
            }
            employeeSheet.DataValidations.AddListValidation($"AT2:AT{maxRows}")
               .Formula.ExcelFormula = $"Masters!$W$2:$W${i + 2}";

            //Bank Code Type
            masterSheet.Cells["X1"].Value = "BankCodeType";
            temp = data.BankCode;
            count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"X{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var dt = employeeSheet.DataValidations.AddListValidation($"BA2:BA{maxRows}");
                dt.Formula.ExcelFormula = $"Masters!$X$2:$X${i + 1}";
                dt.AllowBlank = true;                // optional fields
                dt.ShowErrorMessage = true;
                dt.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                dt.ErrorTitle = "Invalid Selection";
                dt.Error = "Please select a value from the dropdown list only";
            }

            #endregion

            #region === STRICT DATE VALIDATION ===

            string[] dateCols = { "D", "H", "AM", "AN", "AP", "AQ" };

            foreach (var col in dateCols)
            {
                employeeSheet.Cells[$"{col}2:{col}{maxRows}"].Style.Numberformat.Format = "yyyy-mm-dd";

                var dv = employeeSheet.DataValidations.AddDateTimeValidation($"{col}2:{col}{maxRows}");
                dv.Operator = ExcelDataValidationOperator.between;
                dv.Formula.Value = new DateTime(1900, 1, 1);
                dv.Formula2.Value = new DateTime(2100, 1, 1);
                dv.ShowErrorMessage = true;
                dv.Error = "Only valid dates allowed";
            }

            #endregion

            #region === STRICT NUMERIC VALIDATION ===

            string[] numericCols = { "K", "L", "S", "X", "Z", "AA", "AU", "AV" }; // Height, Weight, Pincodes, Contact Numbers

            foreach (var col in numericCols)
            {
                var nv = employeeSheet.DataValidations.AddDecimalValidation($"{col}2:{col}{maxRows}");
                nv.Operator = ExcelDataValidationOperator.greaterThanOrEqual;
                nv.Formula.Value = 0;
                nv.ShowErrorMessage = true;
                nv.Error = "Only numeric values allowed";
            }

            #endregion

            masterSheet.Hidden = eWorkSheetHidden.Hidden;
            employeeSheet.Cells.AutoFitColumns();
            employeeSheet.View.FreezePanes(2, 1);
            masterSheet.Protection.IsProtected = true;
            masterSheet.Protection.SetPassword("hrms");

            return File(
                package.GetAsByteArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Employee_Import_Template_CompanyId_{CompanyId}_LocationId_{LocationId}.xlsx"
            );
        }

        private async Task<EmployeeMasterData> LookupsData(int CompanyId, int LocationId)
        {
            var Nationality = await _dps.GetNationalityNameList();
            var Country = await _dps.GetCountryNameList();
            var Department = await _dps.GetDepartmentNameList(LocationId);
            var Designation = await _dps.GetDesignationNameList(LocationId, null);
            var EmployeeCategory = await _dps.GetCategoryNameList(LocationId, "Employee");
            var SalaryCategory = await _dps.GetCategoryNameList(LocationId, "Salary");
            var Grade = await _dps.GetGradeNameList(LocationId);
            var Gender = await _dps.GetLookupNameList("LKP0002");
            var BloodGroup = await _dps.GetLookupNameList("LKP0006");
            var MaritalStatus = await _dps.GetLookupNameList("LKP0005");
            var GovernmentIdType = await _dps.GetLookupNameList("LKP0003");
            var EmploymentType = await _dps.GetLookupNameList("LKP0001");
            var Relation = await _dps.GetLookupNameList("LKP0010");
            var BankCode = await _dps.GetLookupNameList("LKP0011");

            var CountryCode = await _db.Countries.Select(x => x.PhoneCode).ToListAsync();
            var EmpList = await _db.Employees
                .Where(x => x.EmploymentDetails.LocationId == LocationId && x.Status == "Active")
                .Select(x => x.EmployeeCode).OrderBy(x => x)
                .ToListAsync();


            return new EmployeeMasterData
            {
                Nationality = Nationality,
                Country = Country,
                CountryCode = CountryCode,
                Department = Department,
                Designation = Designation,
                EmployeeCategory = EmployeeCategory,
                SalaryCategory = SalaryCategory,
                Grade = Grade,
                EmpList = EmpList,
                Gender = Gender,
                BloodGroup = BloodGroup,
                MaritalStatus = MaritalStatus,
                GovernmentIdType = GovernmentIdType,
                EmploymentType = EmploymentType,
                Relation = Relation,
                BankCode = BankCode
            };
        }

        private async Task<EmployeeMasterData> GetCachedLookups(int companyId, int locationId)
        {
            string cacheKey = $"EMPLOYEE_LOOKUPS_{companyId}_{locationId}";

            if (!_cache.TryGetValue(cacheKey, out EmployeeMasterData data))
            {
                // HIT DATABASE ONLY IF NOT IN CACHE
                data = await LookupsData(companyId, locationId);

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
                    SlidingExpiration = TimeSpan.FromMinutes(15),
                    Priority = CacheItemPriority.High
                };

                _cache.Set(cacheKey, data, cacheOptions);
            }

            return data;
        }

        #endregion

        #region Import Employee Data

        public async Task<IActionResult> EmployeeData()
        {
            ViewBag.Companies = await _dps.GetCompanySelectList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ImportEmployeeData(int CompanyId, int LocationId, IFormFile file_input)
        {
            if (file_input == null || file_input.Length == 0)
                return BadRequest("Excel file is required.");

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var errorEntries = new List<ImportErrorDTO>();

            var qualToImport = new List<EmployeeQualifications>();
            var expToImport = new List<EmployeeExperiences>();
            var docToImport = new List<EmployeeDocuments>();

            using var transaction = await _db.Database.BeginTransactionAsync();

            try
            {
                using var stream = file_input.OpenReadStream();
                using var package = new ExcelPackage(stream);

                var qw = package.Workbook.Worksheets["Qualifications"];
                var ew = package.Workbook.Worksheets["Experiences"];
                var dw = package.Workbook.Worksheets["Documents"];

                if (qw == null && ew == null && dw == null)
                    return BadRequest("EmployeeData sheet not found.");

                var empCodes = _db.Employees
                    .Where(x => x.Status == "Active" && x.EmploymentDetails != null && x.EmploymentDetails.CompanyId == CompanyId && x.EmploymentDetails.LocationId == LocationId && x.EmployeeCode != "ETempCode")
                    .ToDictionary(e => e.EmployeeCode!, e => e.Id);

                int rowCount = qw.Dimension.End.Row;

                for (int row = 2; row <= rowCount; row++)
                {
                    if (qw.Cells[row, 1].Value == null)
                        continue;

                    int rowNumber = row;

                    string emp = qw.Cells[row, 1].Text;

                    if (string.IsNullOrWhiteSpace(emp) || !empCodes.ContainsKey(emp))
                    {
                        errorEntries.Add(new("Qualifications", rowNumber, "Invalid or missing Employee"));
                        continue;
                    }

                    var temp = new EmployeeQualifications
                    {
                        EmployeeId = !string.IsNullOrWhiteSpace(emp) ? empCodes[emp] : 0,
                        Name = qw.Cells[row, 2].Text,
                        Institute = qw.Cells[row, 3].Text,
                        From = int.TryParse(qw.Cells[row, 4].Text, out var from) ? from : 1900,
                        To = int.TryParse(qw.Cells[row, 5].Text, out var to) ? to : 1900,
                        Grade = decimal.TryParse(qw.Cells[row, 6].Text, out var grade) ? grade : null,
                        CertificatePath = null
                    };

                    qualToImport.Add(temp);
                }

                rowCount = ew.Dimension.End.Row;
                for (int row = 2; row <= rowCount; row++)
                {
                    if (ew.Cells[row, 1].Value == null)
                        continue;

                    int rowNumber = row;

                    string emp = ew.Cells[row, 1].Text;

                    if (string.IsNullOrWhiteSpace(emp) || !empCodes.ContainsKey(emp))
                    {
                        errorEntries.Add(new("Experiences", rowNumber, "Invalid or missing Employee"));
                        continue;
                    }

                    var temp = new EmployeeExperiences
                    {
                        EmployeeId = !string.IsNullOrWhiteSpace(emp) ? empCodes[emp] : 0,
                        CompanyName = ew.Cells[row, 2].Text,
                        Designation = ew.Cells[row, 3].Text,
                        From = DateOnly.TryParse(ew.Cells[row, 4].Text, out var from) ? from : DateOnly.FromDateTime(DateTime.Now),
                        To = DateOnly.TryParse(ew.Cells[row, 5].Text, out var to) ? to : DateOnly.FromDateTime(DateTime.Now),
                        TotalYears = Math.Round((((to.Year - from.Year) * 12) + (to.Month - from.Month) - (to.Day < from.Day ? 1 : 0)) / 12m, 2),
                        CertificatePath = null
                    };

                    expToImport.Add(temp);
                }

                rowCount = dw.Dimension.End.Row;
                for (int row = 2; row <= rowCount; row++)
                {
                    if (dw.Cells[row, 1].Value == null)
                        continue;

                    int rowNumber = row;

                    string emp = dw.Cells[row, 1].Text;

                    if (string.IsNullOrWhiteSpace(emp) || !empCodes.ContainsKey(emp))
                    {
                        errorEntries.Add(new("Documents", rowNumber, "Invalid or missing Employee"));
                        continue;
                    }

                    var temp = new EmployeeDocuments
                    {
                        EmployeeId = !string.IsNullOrWhiteSpace(emp) ? empCodes[emp] : 0,
                        DocumentName = dw.Cells[row, 2].Text,
                        DocumentValue = dw.Cells[row, 3].Text,
                        ExpiryDate = DateOnly.TryParse(dw.Cells[row, 4].Text, out var from) ? from : DateOnly.FromDateTime(DateTime.Now),
                        DocumentPath = null
                    };

                    docToImport.Add(temp);
                }



                if (qualToImport.Any())
                {
                    await _db.EmployeeQualifications.AddRangeAsync(qualToImport);
                }
                if (expToImport.Any())
                {
                    await _db.EmployeeExperiences.AddRangeAsync(expToImport);
                }
                if (docToImport.Any())
                {
                    await _db.EmployeeDocuments.AddRangeAsync(docToImport);
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
            if (errorEntries.Count == 0)
            {
                TempData["SuccessMessage"] = "Employee Data Imported Successfully.";
                return RedirectToAction("Index", "Employees");
            }
            return Ok(new
            {
                Failed = errorEntries.Count,
                Errors = errorEntries
            });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadDataTemplate(int CompanyId, int LocationId)
        {
            return await DownloadEmployeeDataExcelTemplate(CompanyId, LocationId);

        }
        private async Task<IActionResult> DownloadEmployeeDataExcelTemplate(int CompanyId, int LocationId)
        {

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var package = new ExcelPackage();

            var qSheet = package.Workbook.Worksheets.Add("Qualifications");
            var eSheet = package.Workbook.Worksheets.Add("Experiences");
            var dSheet = package.Workbook.Worksheets.Add("Documents");
            var masterSheet = package.Workbook.Worksheets.Add("Masters");

            int maxRows = 1000;

            #region === HEADERS ===
            string[] qHeaders = { "Employee*", "Qualification Name*", "Institute*", "From Year*", "To Year*", "Grade" };
            string[] eHeaders = { "Employee*", "Company Name*", "Designation*", "From Date*", "To Date*" };
            string[] dHeaders = { "Employee*", "Document Name", "Document Value", "Expiry Date" };

            int i = 0;
            for (i = 0; i < qHeaders.Length; i++)
            {
                var cell = qSheet.Cells[1, i + 1];
                cell.Value = qHeaders[i];
                cell.Style.Font.Bold = true;

                if (qHeaders[i].EndsWith("*"))
                    cell.Style.Font.Color.SetColor(System.Drawing.Color.Red);
            }
            i = 0;
            for (i = 0; i < eHeaders.Length; i++)
            {
                var cell = eSheet.Cells[1, i + 1];
                cell.Value = eHeaders[i];
                cell.Style.Font.Bold = true;

                if (eHeaders[i].EndsWith("*"))
                    cell.Style.Font.Color.SetColor(System.Drawing.Color.Red);
            }
            i = 0;
            for (i = 0; i < dHeaders.Length; i++)
            {
                var cell = dSheet.Cells[1, i + 1];
                cell.Value = dHeaders[i];
                cell.Style.Font.Bold = true;

                if (dHeaders[i].EndsWith("*"))
                    cell.Style.Font.Color.SetColor(System.Drawing.Color.Red);
            }
            #endregion

            var data = await GetCachedLookupsEmpData(CompanyId, LocationId);
            #region === MASTER DATA ===


            masterSheet.Cells["A1"].Value = "Employee";
            var temp = data.EmpList;
            var count = temp.Count;
            for (i = 0; i < count; i++)
            {
                masterSheet.Cells[$"A{i + 2}"].Value = temp[i];
            }
            if (count > 0)
            {
                var qe1 = qSheet.DataValidations.AddListValidation($"A2:A{maxRows}");
                qe1.Formula.ExcelFormula = $"Masters!$A$2:$A${i + 2}";
                qe1.ShowErrorMessage = true;
                qe1.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                qe1.ErrorTitle = "Invalid Selection";
                qe1.Error = "Please select a value from the dropdown list only";

                var ee1 = eSheet.DataValidations.AddListValidation($"A2:A{maxRows}");
                ee1.Formula.ExcelFormula = $"Masters!$A$2:$A${i + 2}";
                ee1.ShowErrorMessage = true;
                ee1.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                ee1.ErrorTitle = "Invalid Selection";
                ee1.Error = "Please select a value from the dropdown list only";

                var de1 = dSheet.DataValidations.AddListValidation($"A2:A{maxRows}");
                de1.Formula.ExcelFormula = $"Masters!$A$2:$A${i + 2}";
                de1.ShowErrorMessage = true;
                de1.ErrorStyle = ExcelDataValidationWarningStyle.stop;
                de1.ErrorTitle = "Invalid Selection";
                de1.Error = "Please select a value from the dropdown list only";
            }

            #endregion

            #region === STRICT DATE VALIDATION ===

            string[] dateCols = { "D", "E" };

            foreach (var col in dateCols)
            {
                eSheet.Cells[$"{col}2:{col}{maxRows}"].Style.Numberformat.Format = "yyyy-mm-dd";

                var dv = eSheet.DataValidations.AddDateTimeValidation($"{col}2:{col}{maxRows}");
                dv.Operator = ExcelDataValidationOperator.between;
                dv.Formula.Value = new DateTime(1900, 1, 1);
                dv.Formula2.Value = new DateTime(2100, 1, 1);
                dv.ShowErrorMessage = true;
                dv.Error = "Only valid dates allowed";

                dSheet.Cells[$"{col}2:{col}{maxRows}"].Style.Numberformat.Format = "yyyy-mm-dd";

                dv = dSheet.DataValidations.AddDateTimeValidation($"{col}2:{col}{maxRows}");
                dv.Operator = ExcelDataValidationOperator.between;
                dv.Formula.Value = new DateTime(1900, 1, 1);
                dv.Formula2.Value = new DateTime(2100, 1, 1);
                dv.ShowErrorMessage = true;
                dv.Error = "Only valid dates allowed";
            }

            #endregion

            #region === STRICT NUMERIC VALIDATION ===

            string[] numericCols = { "D", "E" }; // Height, Weight, Pincodes, Contact Numbers

            foreach (var col in numericCols)
            {
                var nv = qSheet.DataValidations.AddIntegerValidation($"{col}2:{col}{maxRows}");
                nv.Operator = ExcelDataValidationOperator.between;
                nv.Formula.Value = 1900;
                nv.Formula2.Value = 2100;
                nv.ShowErrorMessage = true;
                nv.Error = "Only valid years allowed";
            }

            #endregion

            masterSheet.Hidden = eWorkSheetHidden.Hidden;
            qSheet.Cells.AutoFitColumns();
            eSheet.Cells.AutoFitColumns();
            dSheet.Cells.AutoFitColumns();
            qSheet.View.FreezePanes(2, 1);
            eSheet.View.FreezePanes(2, 1);
            dSheet.View.FreezePanes(2, 1);
            masterSheet.Protection.IsProtected = true;
            masterSheet.Protection.SetPassword("hrms");

            return File(
                package.GetAsByteArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Employee_Data_Import_Template_CompanyId_{CompanyId}_LocationId_{LocationId}.xlsx"
            );
        }
        private async Task<EmployeeMasterData> LookupsEmpData(int LocationId)
        {

            var EmpList = await _db.Employees
                .Where(x => x.EmploymentDetails.LocationId == LocationId && x.Status == "Active")
                .Select(x => x.EmployeeCode).OrderBy(x => x)
                .ToListAsync();
            return new EmployeeMasterData
            {
                EmpList = EmpList,
            };
        }
        private async Task<EmployeeMasterData> GetCachedLookupsEmpData(int companyId, int locationId)
        {
            string cacheKey = $"EMPLOYEE_Data_LOOKUPS_{companyId}_{locationId}";

            if (!_cache.TryGetValue(cacheKey, out EmployeeMasterData data))
            {
                // HIT DATABASE ONLY IF NOT IN CACHE
                data = await LookupsEmpData(locationId);

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
                    SlidingExpiration = TimeSpan.FromMinutes(15),
                    Priority = CacheItemPriority.High
                };

                _cache.Set(cacheKey, data, cacheOptions);
            }

            return data;
        }

        #endregion


        #region Export Data
        public byte[] GenerateEmployeeFullExcel(List<EmployeeExportDTO> employees, List<QualificationExportDTO> qualifications, List<ExperienceExportDTO> experiences)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var package = new ExcelPackage();

            // Sheet 1: Employees
            var empSheet = package.Workbook.Worksheets.Add("Employees");
            empSheet.Cells["A1"].LoadFromCollection(employees, true);
            empSheet.Cells.AutoFitColumns();
            empSheet.View.FreezePanes(2, 1);

            // Sheet 2: Qualifications
            var qualSheet = package.Workbook.Worksheets.Add("Qualifications");
            qualSheet.Cells["A1"].LoadFromCollection(qualifications, true);
            qualSheet.Cells.AutoFitColumns();
            qualSheet.View.FreezePanes(2, 1);

            // Sheet 3: Experience
            var expSheet = package.Workbook.Worksheets.Add("Experience");
            expSheet.Cells["A1"].LoadFromCollection(experiences, true);
            expSheet.Cells.AutoFitColumns();
            expSheet.View.FreezePanes(2, 1);

            return package.GetAsByteArray();
        }
        public async Task<IActionResult> ExportData()
        {
            List<EmployeeExportDTO> emp = await _db.Employees
                .Select(x => new EmployeeExportDTO
                {
                    EmployeeCode = x.EmployeeCode,
                    FullName = (x.FirstName ?? "") + " " + (x.LastName ?? ""),
                    DateOfBirth = x.DateOfBirth,
                    Gender = x.Gender,
                    BloodGroup = x.BloodGroup,
                    MaritalStatus = x.MaritalStatus,
                    AnniversaryDate = x.AnniversaryDate,
                    Religion = x.Religion,
                    Nationality = x.Nationality,
                    Height = x.Height,
                    Weight = x.Weight,
                    GovernmentIdType = x.GovernmentIdType,
                    GovernmentIdNumber = x.GovernmentIdNumber,

                    // Current Address
                    CurrentAddress_AddressLine = x.CurrentAddress != null ? x.CurrentAddress.AddressLine : null,
                    CurrentAddress_Country = x.CurrentAddress != null ? x.CurrentAddress.Country : null,
                    CurrentAddress_State = x.CurrentAddress != null ? x.CurrentAddress.State : null,
                    CurrentAddress_City = x.CurrentAddress != null ? x.CurrentAddress.City : null,
                    CurrentAddress_PinCode = x.CurrentAddress != null ? x.CurrentAddress.PinCode : null,

                    // Permanent Address
                    PermanentAddress_AddressLine = x.PermanentAddress != null ? x.PermanentAddress.AddressLine : null,
                    PermanentAddress_Country = x.PermanentAddress != null ? x.PermanentAddress.Country : null,
                    PermanentAddress_State = x.PermanentAddress != null ? x.PermanentAddress.State : null,
                    PermanentAddress_City = x.PermanentAddress != null ? x.PermanentAddress.City : null,
                    PermanentAddress_PinCode = x.PermanentAddress != null ? x.PermanentAddress.PinCode : null,

                    CountryCode = x.CountryCode,
                    ContactNumber = x.ContactNumber,
                    AlternateContactNumber = x.AlternateContactNumber,
                    PersonalEmail = x.PersonalEmail,
                    WorkEmail = x.WorkEmail,
                    Status = x.Status,

                    // Employment Details
                    CompanyName = x.EmploymentDetails != null && x.EmploymentDetails.Company != null
                                    ? x.EmploymentDetails.Company.CompanyName
                                    : null,

                    LocationName = x.EmploymentDetails != null && x.EmploymentDetails.Location != null
                                    ? x.EmploymentDetails.Location.LocationName
                                    : null,

                    DepartmentName = x.EmploymentDetails != null && x.EmploymentDetails.Department != null
                                    ? x.EmploymentDetails.Department.DepartmentName
                                    : null,

                    DesignationName = x.EmploymentDetails != null && x.EmploymentDetails.Designation != null
                                    ? x.EmploymentDetails.Designation.DesignationName
                                    : null,

                    EmploymentType = x.EmploymentDetails != null ? x.EmploymentDetails.EmploymentType : null,

                    EmployeeCategory = x.EmploymentDetails != null && x.EmploymentDetails.EmployeeCategory != null
                                    ? x.EmploymentDetails.EmployeeCategory.CategoryName
                                    : null,

                    SalaryCategory = x.EmploymentDetails != null && x.EmploymentDetails.SalaryCategory != null
                                    ? x.EmploymentDetails.SalaryCategory.CategoryName
                                    : null,

                    Grade = x.EmploymentDetails != null && x.EmploymentDetails.Grade != null
                                    ? x.EmploymentDetails.Grade.GradeName
                                    : null,

                    ReportingManagerCode = x.EmploymentDetails != null && x.EmploymentDetails.ReportingManager != null
                                    ? x.EmploymentDetails.ReportingManager.EmployeeCode
                                    : null,

                    HODCode = x.EmploymentDetails != null && x.EmploymentDetails.HOD != null
                                    ? x.EmploymentDetails.HOD.EmployeeCode
                                    : null,

                    DateOfJoining = x.EmploymentDetails != null ? x.EmploymentDetails.DateOfJoining : null,
                    ConfirmationDate = x.EmploymentDetails != null ? x.EmploymentDetails.ConfirmationDate : null,
                    ProbationPeriod = x.EmploymentDetails != null ? x.EmploymentDetails.ProbationPeriod : null,
                    ResignationDate = x.EmploymentDetails != null ? x.EmploymentDetails.ResignationDate : null,
                    LastWorkingDate = x.EmploymentDetails != null ? x.EmploymentDetails.LastWorkingDate : null,

                    // Emergency Contact
                    Emergency_ContactName = x.EmergencyContacts != null ? x.EmergencyContacts.ContactName : null,
                    Emergency_Relationship = x.EmergencyContacts != null ? x.EmergencyContacts.Relationship : null,
                    Emergency_CountryCode = x.EmergencyContacts != null ? x.EmergencyContacts.CountryCode : null,
                    Emergency_ContactNumber = x.EmergencyContacts != null ? x.EmergencyContacts.ContactNumber : null,
                    Emergency_AlternateContactNumber = x.EmergencyContacts != null ? x.EmergencyContacts.AlternateContactNumber : null,
                    Emergency_EmailAddress = x.EmergencyContacts != null ? x.EmergencyContacts.EmailAddress : null,

                    // Bank Details
                    BankName = x.BankDetails != null ? x.BankDetails.BankName : null,
                    AccountNumber = x.BankDetails != null ? x.BankDetails.AccountNumber : null,
                    BranchName = x.BankDetails != null ? x.BankDetails.BranchName : null,
                    BankCodeType = x.BankDetails != null ? x.BankDetails.BankCodeType : null,
                    BankCode = x.BankDetails != null ? x.BankDetails.BankCode : null,
                    ESICNumber = x.BankDetails != null ? x.BankDetails.ESICNumber : null,
                    UANNumber = x.BankDetails != null ? x.BankDetails.UANNumber : null,
                    PFNumber = x.BankDetails != null ? x.BankDetails.PFNumber : null
                })
                .AsNoTracking()
                .ToListAsync();

            List<QualificationExportDTO> qual = await _db.EmployeeQualifications.Select(x => new QualificationExportDTO
            {
                EmployeeCode = x.Employee.EmployeeCode,
                EmployeeName = x.Employee.GetFullName(),
                EmployeeStatus = x.Employee.Status,
                Name = x.Name,
                Institute = x.Institute,
                From = x.From,
                To = x.To,
                Grade = x.Grade,
            }).AsNoTracking().ToListAsync();
            List<ExperienceExportDTO> exp = await _db.EmployeeExperiences.Select(x => new ExperienceExportDTO
            {
                EmployeeCode = x.Employee.EmployeeCode,
                EmployeeName = x.Employee.GetFullName(),
                EmployeeStatus = x.Employee.Status,
                CompanyName = x.CompanyName,
                Designation = x.Designation,
                From = x.From,
                To = x.To,
                TotalYears = x.TotalYears
            }).AsNoTracking().ToListAsync();
            var excelBytes = GenerateEmployeeFullExcel(emp, qual, exp);

            return File(
                excelBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Employees_Master_{DateTime.Now:ddMMyyyy}.xlsx"
            );
        }
        #endregion
    }
}
#region Internal Classes
internal class ImportErrorDTO
{
    public string Sheet { get; set; }
    public int RowNumber { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public ImportErrorDTO(string sheet, int rowNumber, string errorMessage)
    {
        Sheet = sheet;
        RowNumber = rowNumber;
        ErrorMessage = errorMessage;
    }
}
internal class EmployeeMasterData
{
    public List<string>? Nationality { get; set; }
    public List<string>? Country { get; set; }
    public List<string>? CountryCode { get; set; }
    public List<string>? Department { get; set; }
    public List<string>? Designation { get; set; }
    public List<string>? EmployeeCategory { get; set; }
    public List<string>? SalaryCategory { get; set; }
    public List<string>? Grade { get; set; }
    public List<string>? EmpList { get; set; }
    public List<string>? Gender { get; set; }
    public List<string>? BloodGroup { get; set; }
    public List<string>? MaritalStatus { get; set; }
    public List<string>? GovernmentIdType { get; set; }
    public List<string>? EmploymentType { get; set; }
    public List<string>? Relation { get; set; }
    public List<string>? BankCode { get; set; }
}

#endregion
