//using HRMS2.Data;
//using HRMS2.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Newtonsoft.Json;

//namespace HRMS2.Controllers
//{
//    public class NotificationSetupController : Controller
//    {
//        private readonly HRMSDbContext _context;

//        public NotificationSetupController(HRMSDbContext context)
//        {
//            _context = context;
//        }
//        // =====================================================
//        // INDEX
//        // =====================================================
//        public IActionResult Index()
//        {
//            var data = (
//                from r in _context.NotificationRules

//                join l in _context.LookupDetails
//                    on r.DocumentTId equals l.Id into docJoin

//                from d in docJoin.DefaultIfEmpty()

//                orderby r.Id descending

//                select new NotificationRule
//                {
//                    Id = r.Id,

//                    CompanyId = r.CompanyId,

//                    LocationId = r.LocationId,

//                    RuleId = r.RuleId,

//                    RuleName = r.RuleName,

//                    DocumentTId = r.DocumentTId,

//                    // DISPLAY DOCUMENT NAME
//                    DocumentType = d != null
//                        ? d.DetailName
//                        : "",

//                    RecipientId = r.RecipientId,

//                    RuleScope = r.RuleScope,

//                    Statuses = r.Statuses,

//                    RecipientType = r.RecipientType,

//                    FrequencyType = r.FrequencyType,

//                    IntervalValue = r.IntervalValue,

//                    IntervalUnit = r.IntervalUnit,

//                    RepeatCount = r.RepeatCount,

//                    DelayHours = r.DelayHours,

//                    Channels = r.Channels,

//                    IsActive = r.IsActive,

//                    CreatedBy = r.CreatedBy,

//                    CreatedDate = r.CreatedDate
//                }

//            ).ToList();

//            return View(data);
//        }

//        //public IActionResult Index()
//        //{
//        //    var data = _context.NotificationRules
//        //        .OrderByDescending(x => x.Id)
//        //        .ToList();

//        //    return View(data);
//        //}

//        // =====================================================
//        // CREATE GET
//        // =====================================================
//        public IActionResult Create()
//        {
//            LoadDropdowns();

//            NotificationRuleVM model = new NotificationRuleVM();

//            model.Rules.Add(new NotificationRule());

//            return View(model);
//        }

//        // =====================================================
//        // CREATE POST
//        // =====================================================
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public IActionResult Create(NotificationRuleVM model)
//        {
//            try
//            {
//                if (ModelState.IsValid)
//                {
//                    foreach (var item in model.Rules)
//                    {
//                        // ====================================
//                        // GET DOCUMENT NAME FROM LOOKUP
//                        // ====================================

//                        var document = _context.LookupDetails
//                            .FirstOrDefault(x => x.Id == item.DocumentTId);

//                        if (document != null)
//                        {
//                            item.DocumentType = document.DetailName;
//                        }

//                        // ====================================
//                        // GENERATE RULE ID
//                        // ====================================

//                        int count = _context.NotificationRules.Count() + 1;

//                        item.RuleId = "NR" + count.ToString("D3");

//                        // ====================================
//                        // SAVE RULE
//                        // ====================================

//                        item.CompanyId = model.CompanyId;

//                        item.LocationId = model.LocationId;

//                        item.CreatedDate = DateTime.Now;

//                        item.CreatedBy = HttpContext.Session.GetString("UserName");

//                        item.IsActive = true;

//                        _context.NotificationRules.Add(item);

//                        _context.SaveChanges();

//                        // ====================================
//                        // SAVE NOTIFICATION QUEUE
//                        // ====================================

//                        NotificationQueue queue = new NotificationQueue()
//                        {
//                            RuleId = item.RuleId,

//                            DocumentTId = item.DocumentTId,

//                            DocumentType = item.DocumentType,

//                            DocumentId = 0,

//                            Message =
//                                $"Rule created for {item.DocumentType} ({item.Statuses})",

//                            RecipientId = item.RecipientId ?? 0,

//                            RecipientType = item.RecipientType,

//                            Status = "Pending",

//                            CreatedDate = DateTime.Now,

//                            SentDate = DateTime.Now,

//                            IsPopupShown = false
//                        };

//                        _context.NotificationQueue.Add(queue);
//                    }

//                    _context.SaveChanges();

//                    TempData["msg"] =
//                        "Notification Rule Created Successfully";

//                    return RedirectToAction(nameof(Index));
//                }
//            }
//            catch (Exception ex)
//            {
//                TempData["msg"] = ex.Message;
//            }

//            LoadDropdowns();

//            return View(model);
//        }

//        // =====================================================
//        // EDIT GET
//        // =====================================================
//        public IActionResult Edit(int id)
//        {
//            var data = _context.NotificationRules
//                .FirstOrDefault(x => x.Id == id);

//            if (data == null)
//                return NotFound();

//            NotificationRuleVM model = new NotificationRuleVM();

//            model.CompanyId = data.CompanyId;

//            model.LocationId = data.LocationId;

//            model.Rules.Add(new NotificationRule
//            {
//                Id = data.Id,

//                RuleId = data.RuleId,

//                RuleName = data.RuleName,

//                DocumentType = data.DocumentType,

//                DocumentTId = data.DocumentTId,

//                RuleScope = data.RuleScope,

//                Statuses = data.Statuses,

//                RecipientType = data.RecipientType,

//                RecipientId = data.RecipientId,

//                FrequencyType = data.FrequencyType,

//                IntervalValue = data.IntervalValue,

//                IntervalUnit = data.IntervalUnit,

//                RepeatCount = data.RepeatCount,

//                DelayHours = data.DelayHours,

//                Channels = data.Channels,

//                IsActive = data.IsActive,

//                CreatedBy = data.CreatedBy,

//                CreatedDate = data.CreatedDate
//            });

//            LoadDropdowns();

//            return View(model);
//        }

//        // =====================================================
//        // EDIT POST
//        // =====================================================
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public IActionResult Edit(NotificationRuleVM model)
//        {
//            try
//            {
//                if (ModelState.IsValid)
//                {
//                    foreach (var item in model.Rules)
//                    {
//                        var data = _context.NotificationRules
//                            .FirstOrDefault(x => x.Id == item.Id);

//                        if (data != null)
//                        {
//                            // ====================================
//                            // GET DOCUMENT NAME FROM LOOKUP
//                            // ====================================

//                            string documentName = "";

//                            var document = _context.LookupDetails
//                                .FirstOrDefault(x => x.Id == item.DocumentTId);

//                            if (document != null)
//                            {
//                                documentName = document.DetailName;
//                            }

//                            // ====================================
//                            // UPDATE RULE TABLE
//                            // ====================================

//                            data.CompanyId = model.CompanyId;

//                            data.LocationId = model.LocationId;

//                            data.RuleName = item.RuleName;

//                            data.DocumentType = documentName;

//                            data.DocumentTId = item.DocumentTId;

//                            data.RuleScope = item.RuleScope;

//                            data.Statuses = item.Statuses;

//                            data.RecipientType = item.RecipientType;

//                            data.RecipientId = item.RecipientId;

//                            data.FrequencyType = item.FrequencyType;

//                            data.IntervalValue = item.IntervalValue;

//                            data.IntervalUnit = item.IntervalUnit;

//                            data.RepeatCount = item.RepeatCount;

//                            data.DelayHours = item.DelayHours;

//                            data.Channels = item.Channels;

//                            data.IsActive = item.IsActive;

//                            // ====================================
//                            // UPDATE NOTIFICATION QUEUE
//                            // ====================================

//                            var queueData = _context.NotificationQueue
//                                .Where(x => x.RuleId == data.RuleId)
//                                .ToList();

//                            foreach (var q in queueData)
//                            {
//                                q.DocumentType = documentName;

//                                q.DocumentTId = item.DocumentTId;

//                                q.RecipientId = item.RecipientId ?? 0;

//                                q.RecipientType = item.RecipientType;

//                                q.Message =
//                                    $"Rule updated for {documentName} ({item.Statuses})";

//                                q.Status = "Pending";

//                                q.SentDate = DateTime.Now;
//                            }
//                        }
//                    }

//                    _context.SaveChanges();

//                    TempData["msg"] = "Updated Successfully";

//                    return RedirectToAction(nameof(Index));
//                }
//            }
//            catch (Exception ex)
//            {
//                TempData["msg"] = ex.Message;
//            }

//            LoadDropdowns();

//            return View(model);
//        }

//        // =====================================================
//        // DELETE
//        // =====================================================
//        public IActionResult Delete(int id)
//        {
//            var data = _context.NotificationRules.Find(id);

//            if (data == null)
//                return NotFound();

//            var queueData = _context.NotificationQueue
//                .Where(x => x.RuleId == data.RuleId)
//                .ToList();

//            if (queueData.Any())
//            {
//                _context.NotificationQueue.RemoveRange(queueData);
//            }

//            _context.NotificationRules.Remove(data);

//            _context.SaveChanges();

//            TempData["msg"] = "Rule Deleted Successfully";

//            return RedirectToAction(nameof(Index));
//        }

//        // =====================================================
//        // TOGGLE STATUS
//        // =====================================================
//        public IActionResult ToggleStatus(int id)
//        {
//            var data = _context.NotificationRules.Find(id);

//            if (data != null)
//            {
//                data.IsActive = !data.IsActive;

//                _context.SaveChanges();
//            }

//            return RedirectToAction(nameof(Index));
//        }

//        // =====================================================
//        // GET LOCATIONS BY COMPANY
//        // =====================================================
//        [HttpGet]
//        public JsonResult GetLocationsByCompany(int companyId)
//        {
//            var data = _context.LocationMasters
//                .Where(x => x.Ref_CompanyId == companyId
//                         && x.IsActive)
//                .Select(x => new
//                {
//                    value = x.LocationId,
//                    text = x.LocationName
//                })
//                .ToList();

//            return Json(data);
//        }

//        // =====================================================
//        // GET RECIPIENT TYPES
//        // =====================================================
//        public JsonResult GetRecipientTypes(
//            int documentTypeId,
//            int companyId,
//            int locationId)
//        {
//            var roles = _context.ApprovalConfigurations
//                .Where(x =>
//                    x.ApprovalTypeId == documentTypeId
//                    && x.CompanyId == companyId
//                    && x.LocationId == locationId
//                    && x.IsActive == true)
//                .ToList();

//            List<int> roleIds = new List<int>();

//            foreach (var item in roles)
//            {
//                if (item.ApproverT1Roles != null)
//                    roleIds.Add(Convert.ToInt32(item.ApproverT1Roles));

//                if (item.ApproverT2Roles != null)
//                    roleIds.Add(Convert.ToInt32(item.ApproverT2Roles));

//                // JSON ROLES
//                if (!string.IsNullOrEmpty(item.ApproverT1Json))
//                {
//                    var jsonRoles =
//                        JsonConvert.DeserializeObject<List<dynamic>>(
//                            item.ApproverT1Json);

//                    foreach (var r in jsonRoles)
//                    {
//                        roleIds.Add((int)r.RoleID);
//                    }
//                }

//                if (!string.IsNullOrEmpty(item.ApproverT2Json))
//                {
//                    var jsonRoles =
//                        JsonConvert.DeserializeObject<List<dynamic>>(
//                            item.ApproverT2Json);

//                    foreach (var r in jsonRoles)
//                    {
//                        roleIds.Add((int)r.RoleID);
//                    }
//                }
//            }

//            roleIds = roleIds.Distinct().ToList();

//            var data = _context.Roles
//                .Where(x => roleIds.Contains(x.RoleID))
//                .Select(x => new
//                {
//                    value = x.RoleID,
//                    text = x.RoleName
//                })
//                .ToList();

//            return Json(data);
//        }

//        // =====================================================
//        // GET STATUS
//        // =====================================================
//        [HttpGet]
//        public JsonResult GetStatuses(string documentType)
//        {
//            List<string> statusList = new List<string>();

//            if (documentType == "Attendance")
//            {
//                statusList = _context.AttendanceRule
//                    .Where(x => x.IsActive == true)
//                    .Select(x => x.Status)
//                    .Distinct()
//                    .ToList();
//            }
//            else
//            {
//                statusList = new List<string>
//                {
//                    "Pending",
//                    "Approved",
//                    "Rejected"
//                };
//            }

//            return Json(statusList);
//        }

//        // =====================================================
//        // LOAD DROPDOWNS
//        // =====================================================
//        private void LoadDropdowns()
//        {
//            ViewBag.DocumentTypes = GetLookupOptionsByCode("LKP0019");

//            ViewBag.Companies = _context.CompanyMasters
//                .Where(x => x.IsActive)
//                .OrderBy(x => x.CompanyName)
//                .Select(x => new SelectListItem
//                {
//                    Value = x.CompanyId.ToString(),
//                    Text = x.CompanyName
//                })
//                .ToList();

//            ViewBag.Locations = new List<SelectListItem>();
//        }

//        // =====================================================
//        // LOOKUP OPTIONS
//        // =====================================================
//        private List<SelectListItem> GetLookupOptionsByCode(string code)
//        {
//            var lookup = _context.Lookups
//                .FirstOrDefault(l =>
//                    l.LookupCode == code
//                    && l.Status);

//            if (lookup == null)
//                return new List<SelectListItem>();

//            return _context.LookupDetails
//                .Where(ld =>
//                    ld.RefLookupId == lookup.id
//                    && ld.Status)
//                .OrderBy(ld => ld.DetailName)
//                .Select(ld => new SelectListItem
//                {
//                    Value = ld.Id.ToString(),
//                    Text = ld.DetailName
//                })
//                .ToList();
//        }
//    }
//}


using HRMS2.Data;
using HRMS2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HRMS2.Controllers
{
    public class NotificationSetupController : Controller
    {
        private readonly HRMSDbContext _context;

        public NotificationSetupController(HRMSDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var data = (
                from r in _context.NotificationRules

                join l in _context.LookupDetails
                    on r.DocumentType equals l.Id.ToString() into docJoin

                from d in docJoin.DefaultIfEmpty()

                orderby r.Id descending

                select new NotificationRule
                {
                    Id = r.Id,
                    CompanyId = r.CompanyId,
                    LocationId = r.LocationId,
                    RuleId = r.RuleId,
                    RuleName = r.RuleName,
                    DocumentType = r.DocumentType,
                    DocumentTId = r.DocumentTId,

                    // DISPLAY DOCUMENT NAME
                    DocumentName = d != null ? d.DetailName : "",

                    RecipientId = r.RecipientId,
                    RuleScope = r.RuleScope,
                    Statuses = r.Statuses,
                    RecipientType = r.RecipientType,
                    FrequencyType = r.FrequencyType,
                    IntervalValue = r.IntervalValue,
                    IntervalUnit = r.IntervalUnit,
                    RepeatCount = r.RepeatCount,
                    DelayHours = r.DelayHours,
                    Channels = r.Channels,
                    IsActive = r.IsActive,
                    CreatedBy = r.CreatedBy,
                    CreatedDate = r.CreatedDate
                }

            ).ToList();

            return View(data);
        }

        //public IActionResult Index()
        //{
        //    var data = _context.NotificationRules
        //        .OrderByDescending(x => x.Id)
        //        .ToList();

        //    return View(data);
        //}

        public IActionResult Edit(int id)
        {
            var data = _context.NotificationRules.Find(id);

            if (data == null)
                return NotFound();

            NotificationRuleVM model = new NotificationRuleVM();

            // Header
            model.CompanyId = data.CompanyId;
            model.LocationId = data.LocationId;

            // Add row into Rules list
            model.Rules.Add(new NotificationRule
            {
                Id = data.Id,
                RuleId = data.RuleId,
                RuleName = data.RuleName,
                DocumentType = data.DocumentType,
                DocumentTId = data.DocumentTId,
                RuleScope = data.RuleScope,
                Statuses = data.Statuses,
                RecipientType = data.RecipientType,
                RecipientId = data.RecipientId,
                FrequencyType = data.FrequencyType,
                IntervalValue = data.IntervalValue,
                IntervalUnit = data.IntervalUnit,
                RepeatCount = data.RepeatCount,
                DelayHours = data.DelayHours,
                Channels = data.Channels,
                IsActive = data.IsActive,
                CreatedBy = data.CreatedBy,
                CreatedDate = data.CreatedDate
            });

            LoadDropdowns();

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(NotificationRuleVM model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    foreach (var item in model.Rules)
                    {
                        var data = _context.NotificationRules
                            .FirstOrDefault(x => x.Id == item.Id);

                        if (data != null)
                        {
                            // ====================================
                            // GET DOCUMENT NAME
                            // ====================================

                            string documentName = "";

                            var document = _context.DocumentMasters
                                .FirstOrDefault(x => x.DocumentId == item.DocumentTId);

                            if (document != null)
                            {
                                documentName = document.DocumentName;
                            }

                            // ====================================
                            // UPDATE RULE TABLE
                            // ====================================

                            data.CompanyId = model.CompanyId;

                            data.LocationId = model.LocationId;

                            data.RuleName = item.RuleName;

                            // CORRECT VALUES
                            data.DocumentType = documentName;

                            data.DocumentTId = item.DocumentTId;

                            data.RuleScope = item.RuleScope;

                            data.Statuses = item.Statuses;

                            data.RecipientType = item.RecipientType;

                            data.RecipientId = item.RecipientId;

                            data.FrequencyType = item.FrequencyType;

                            data.IntervalValue = item.IntervalValue;

                            data.IntervalUnit = item.IntervalUnit;

                            data.RepeatCount = item.RepeatCount;

                            data.DelayHours = item.DelayHours;

                            data.Channels = item.Channels;

                            data.IsActive = item.IsActive;

                            // ====================================
                            // UPDATE NOTIFICATION QUEUE ALSO
                            // ====================================

                            var queueData = _context.NotificationQueue
                                .Where(x => x.RuleId == data.RuleId)
                                .ToList();

                            foreach (var q in queueData)
                            {
                                q.DocumentType = documentName;

                                q.DocumentTId = item.DocumentTId;

                                q.RecipientId = item.RecipientId ?? 0;

                                q.RecipientType = item.RecipientType;

                                q.Message =
                                    $"Rule updated for {documentName} ({item.Statuses})";

                                q.Status = "Pending";

                                q.SentDate = DateTime.Now;
                            }
                        }
                    }

                    _context.SaveChanges();

                    TempData["msg"] = "Updated Successfully";

                    return RedirectToAction(nameof(Index));
                }
            }
            catch (Exception ex)
            {
                TempData["msg"] = ex.Message;
            }

            LoadDropdowns();

            return View(model);
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public IActionResult Edit(NotificationRuleVM model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        foreach (var item in model.Rules)
        //        {
        //            var data = _context.NotificationRules.Find(item.Id);

        //            if (data != null)
        //            {
        //                data.CompanyId = model.CompanyId;
        //                data.LocationId = model.LocationId;

        //                data.RuleName = item.RuleName;
        //                data.DocumentType = item.DocumentType;
        //                data.DocumentTId = item.DocumentTId;
        //                data.RuleScope = item.RuleScope;
        //                data.Statuses = item.Statuses;
        //                data.RecipientType = item.RecipientType;
        //                data.RecipientId = item.RecipientId;
        //                data.FrequencyType = item.FrequencyType;
        //                data.IntervalValue = item.IntervalValue;
        //                data.IntervalUnit = item.IntervalUnit;
        //                data.RepeatCount = item.RepeatCount;
        //                data.DelayHours = item.DelayHours;
        //                data.Channels = item.Channels;
        //                data.IsActive = item.IsActive;
        //            }
        //        }

        //        _context.SaveChanges();

        //        TempData["msg"] = "Updated Successfully";

        //        return RedirectToAction("Index");
        //    }

        //    LoadDropdowns();

        //    return View(model);
        //}


        // ===============================
        // CREATE GET
        // ===============================
        public IActionResult Create()
        {
            LoadDropdowns();

            NotificationRuleVM model = new NotificationRuleVM();

            model.Rules.Add(new NotificationRule());

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(NotificationRuleVM model)
        {
            if (ModelState.IsValid)
            {
                foreach (var item in model.Rules)
                {
                    int nextNo = _context.NotificationRules.Count() + 1;

                    item.RuleId = "NR" + nextNo.ToString("000");
                    item.CompanyId = model.CompanyId;
                    item.LocationId = model.LocationId;
                    item.CreatedBy = "Admin";
                    item.CreatedDate = DateTime.Now;
                    item.IsActive = true;
                    item.RecipientId = model.RecipientId;




                    _context.NotificationRules.Add(item);

                    var notification = new NotificationQueue
                    {
                        RuleId = item.RuleId,

                        // Store ID
                        DocumentId = item.DocumentTId ?? 0,

                        // Store Name
                        DocumentType = item.DocumentType,

                        // Store ID
                        RecipientId = item.RecipientId ?? 0,

                        // Store Name
                        RecipientType = item.RecipientType,

                        Message = $"Rule created for {item.DocumentType} ({item.Statuses})",

                        Status = "Pending",

                        CreatedDate = DateTime.Now
                    };

                    _context.NotificationQueue.Add(notification);
                }

                _context.SaveChanges();

                TempData["msg"] = "Saved Successfully";

                return RedirectToAction("Index");
            }

            LoadDropdowns();
            return View(model);
        }




        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public IActionResult Create(NotificationRuleVM model)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        foreach (var item in model.Rules)
        //        {
        //            int nextNo = _context.NotificationRules.Count() + 1;

        //            item.RuleId = "NR" + nextNo.ToString("000");
        //            item.CompanyId = model.CompanyId;
        //            item.LocationId = model.LocationId;
        //            item.CreatedBy = "Admin";
        //            item.CreatedDate = DateTime.Now;
        //            item.IsActive = true;
        //            item.RecipientId = model.RecipientId;




        //            _context.NotificationRules.Add(item);

        //            var notification = new NotificationQueue
        //            {
        //                RuleId = item.RuleId,

        //                // Store ID
        //                DocumentId = item.DocumentTId ?? 0,

        //                // Store Name
        //                DocumentType = item.DocumentType,

        //                // Store ID
        //                RecipientId = item.RecipientId ?? 0,

        //                // Store Name
        //                RecipientType = item.RecipientType,

        //                Message = $"Rule created for {item.DocumentType} ({item.Statuses})",

        //                Status = "Pending",

        //                CreatedDate = DateTime.Now
        //            };

        //            _context.NotificationQueue.Add(notification);
        //        }

        //        _context.SaveChanges();

        //        TempData["msg"] = "Saved Successfully";

        //        return RedirectToAction("Index");
        //    }

        //    LoadDropdowns();
        //    return View(model);
        //}



        public JsonResult GetRecipientTypes(int documentTypeId, int companyId, int locationId)
        {
            var roles = _context.ApprovalConfigurations
                .Where(x => x.ApprovalTypeId == documentTypeId
                         && x.CompanyId == companyId
                         && x.LocationId == locationId
                         && x.IsActive == true)
                .ToList();

            List<int> roleIds = new List<int>();

            foreach (var item in roles)
            {
                // From direct columns
                if (item.ApproverT1Roles != null)
                    roleIds.Add(Convert.ToInt32(item.ApproverT1Roles));

                if (item.ApproverT2Roles != null)
                    roleIds.Add(Convert.ToInt32(item.ApproverT2Roles));

                // From JSON (IMPORTANT)
                if (!string.IsNullOrEmpty(item.ApproverT1Json))
                {
                    var jsonRoles = JsonConvert.DeserializeObject<List<dynamic>>(item.ApproverT1Json);
                    foreach (var r in jsonRoles)
                    {
                        roleIds.Add((int)r.RoleID);
                    }
                }

                if (!string.IsNullOrEmpty(item.ApproverT2Json))
                {
                    var jsonRoles = JsonConvert.DeserializeObject<List<dynamic>>(item.ApproverT2Json);
                    foreach (var r in jsonRoles)
                    {
                        roleIds.Add((int)r.RoleID);
                    }
                }
            }

            roleIds = roleIds.Distinct().ToList();

            var data = _context.Roles
                .Where(x => roleIds.Contains(x.RoleID))
                .Select(x => new
                {
                    value = x.RoleID,
                    text = x.RoleName
                }).ToList();

            return Json(data);
        }


        public IActionResult ToggleStatus(int id)
        {
            var data = _context.NotificationRules.Find(id);

            if (data != null)
            {
                data.IsActive = !data.IsActive;
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }


        [HttpGet]
        public JsonResult GetStatuses(string documentType)
        {
            List<string> statusList = new List<string>();

            if (documentType == "Attendance")
            {
                statusList = _context.AttendanceRule
                    .Where(x => x.IsActive == true)
                    .Select(x => x.Status)
                    .Distinct()
                    .ToList();
            }
            else
            {
                statusList = new List<string>
        {
            "Pending",
            "Approved",
            "Rejected"
        };
            }

            return Json(statusList);
        }



        public IActionResult Delete(int id)
        {
            var data = _context.NotificationRules.Find(id);

            if (data == null)
                return NotFound();

            _context.NotificationRules.Remove(data);
            _context.SaveChanges();

            TempData["msg"] = "Rule deleted successfully.";
            return RedirectToAction("Index");
        }

        // ===============================
        // LOCATION DROPDOWN AJAX
        // ===============================
        [HttpGet]
        public JsonResult GetLocationsByCompany(int companyId)
        {
            var data = _context.LocationMasters
                .Where(x => x.Ref_CompanyId == companyId && x.IsActive)
                .Select(x => new
                {
                    value = x.LocationId,
                    text = x.LocationName
                })
                .ToList();

            return Json(data);
        }

        // ===============================
        // LOAD DROPDOWNS
        // ===============================
        private void LoadDropdowns()
        {
            ViewBag.DocumentTypes = GetLookupOptionsByCode("LKP0019");

            ViewBag.Companies = _context.CompanyMasters
                .Where(x => x.IsActive)
                .OrderBy(x => x.CompanyName)
                .Select(x => new SelectListItem
                {
                    Value = x.CompanyId.ToString(),
                    Text = x.CompanyName
                }).ToList();

            ViewBag.Locations = new List<SelectListItem>();
        }


        private List<SelectListItem> GetLookupOptionsByCode(string code)
        {
            var lookup = _context.Lookups.FirstOrDefault(l => l.LookupCode == code && l.Status);
            if (lookup == null) return new List<SelectListItem>();

            return _context.LookupDetails
                .Where(ld => ld.RefLookupId == lookup.id && ld.Status)
                .OrderBy(ld => ld.DetailName)
                .Select(ld => new SelectListItem
                {
                    Value = ld.Id.ToString(),   // This will be ApprovalTypeId
                    Text = ld.DetailName        // This will show the approval type name
                })
                .ToList();
        }

    }
}
