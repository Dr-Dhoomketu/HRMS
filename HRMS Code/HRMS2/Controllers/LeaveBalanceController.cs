using ClosedXML.Excel;
using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HRMS2.Controllers
{
    public class LeaveBalanceController : Controller
    {
        private readonly HRMSDbContext _db;

        public LeaveBalanceController(HRMSDbContext db)
        {
            _db = db;
        }
        public IActionResult Index()
        {
            var leaveTypeIds = _db.LeaveMasters
                .Where(x => x.IsActive && x.LeaveName != null)
                .Select(x => x.LeaveName.Value)
                .Distinct()
                .ToList();

            ViewBag.LeaveTypes = _db.LookupDetails
                .Where(x => leaveTypeIds.Contains(x.Id))
                .OrderBy(x => x.Id)
                .ToList();

            var data = _db.LeaveBalanceDetails
                          .Include(x => x.Employee)
                          .ToList()
                          .GroupBy(x => x.Employee.EmployeeCode)
                          .ToList();

            return View(data);
        }
        // public IActionResult Index()
        // {
        //     var leaveTypeIds = _db.LeaveMasters
        //         .Where(x => x.IsActive == true && x.LeaveName != null)
        //         .Select(x => x.LeaveName.Value)
        //         .Distinct()
        //         .ToList();

        //     ViewBag.LeaveTypes = _db.LookupDetails
        //         .Where(x => leaveTypeIds.Contains(x.Id))
        //         .OrderBy(x => x.Id)
        //         .ToList();

        //     var data = _db.LeaveBalanceDetails
        //.AsEnumerable()
        //.GroupBy(x => _db.Employees
        //    .Where(e => e.Id == x.EmployeeId)
        //    .Select(e => e.EmployeeCode)
        //    .FirstOrDefault())
        //.ToList();

        //     return View(data);
        // }

        public IActionResult DownloadTemplate()
        {
            var leaveTypeIds = _db.LeaveMasters
                .Where(x => x.IsActive && x.LeaveName != null)
                .Select(x => x.LeaveName.Value)
                .Distinct()
                .ToList();

            var leaveNames = _db.LookupDetails
                .Where(x => leaveTypeIds.Contains(x.Id))
                .OrderBy(x => x.Id)
                .ToList();

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("LeaveBalanceTemplate");

            ws.Cell(1, 1).Value = "EmpCode";
            ws.Cell(1, 2).Value = "EmployeeName";

            int col = 3;
            foreach (var leave in leaveNames)
            {
                ws.Cell(1, col).Value = leave.DetailName;
                col++;
            }

            ws.Row(1).Style.Font.Bold = true;

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return File(stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "LeaveBalanceTemplate.xlsx");
        }

        [HttpPost]
        public IActionResult UploadExcel(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please upload a valid Excel file!";
                return RedirectToAction("Index");
            }

            using var transaction = _db.Database.BeginTransaction();

            try
            {
                using var stream = new MemoryStream();
                file.CopyTo(stream);

                using var workbook = new XLWorkbook(stream);
                var worksheet = workbook.Worksheet(1);
                var rows = worksheet.RowsUsed().Skip(1);

                var leaveTypeIds = _db.LeaveMasters
                    .Where(x => x.IsActive && x.LeaveName != null)
                    .Select(x => x.LeaveName.Value)
                    .Distinct()
                    .ToList();

                var leaveTypes = _db.LookupDetails
                    .Where(x => leaveTypeIds.Contains(x.Id))
                    .OrderBy(x => x.Id)
                    .ToList();

                foreach (var row in rows)
                {
                    string empCode = row.Cell(1).GetString().Trim();
                    string excelName = row.Cell(2).GetString().Trim();

                    var employee = _db.Employees
                                      .FirstOrDefault(e => e.EmployeeCode == empCode);

                    if (employee == null)
                        throw new Exception($"Employee not found: {empCode}");

                    string empName = employee.GetFullName().Trim();

                    if (!empName.Equals(excelName, StringComparison.OrdinalIgnoreCase))
                        throw new Exception($"Name mismatch for: {empCode}");

                    // Remove old balance
                    var oldRecords = _db.LeaveBalanceDetails
                                        .Where(x => x.EmployeeId == employee.Id)
                                        .ToList();

                    if (oldRecords.Any())
                        _db.LeaveBalanceDetails.RemoveRange(oldRecords);

                    int colIndex = 3;

                    foreach (var leave in leaveTypes)
                    {
                        string rawValue = row.Cell(colIndex).GetString();

                        if (!decimal.TryParse(rawValue, out decimal leaveCount))
                            throw new Exception($"Invalid leave value for {empCode}");

                        _db.LeaveBalanceDetails.Add(new LeaveBalanceDetail
                        {
                            EmployeeId = employee.Id,
                            EmpName = empName,
                            LeaveDetailId = leave.Id,
                            LeaveCount = leaveCount,
                            LastCreditDate = DateTime.Now
                        });

                        colIndex++;
                    }
                }

                _db.SaveChanges();
                transaction.Commit();

                TempData["Success"] = "Excel uploaded successfully!";
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("Index");
        }

    }
}
