using HRMS2.Data;
using HRMS2.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMS2.Services
{
    public class NotificationEngine
    {
        private readonly HRMSDbContext _context;

        public NotificationEngine(HRMSDbContext context)
        {
            _context = context;
        }

        public async Task ProcessNotifications()
        {
            var rules = await _context.NotificationRules
                .Where(r => r.IsActive)
                .ToListAsync();

            foreach (var rule in rules)
            {
                await ProcessDynamic(rule);
            }
        }

        private async Task ProcessDynamic(NotificationRule rule)
        {
            var dbSet = GetDbSet(rule.DocumentType);
             if (dbSet == null) return;

            var statuses = rule.Statuses.Split(',').Select(s => s.Trim()).ToList();

            // ✅ Convert to IEnumerable FIRST (important)
            var dataList = ((IEnumerable<object>)dbSet).ToList();

            foreach (var item in dataList)
            {
                var type = item.GetType();

                var statusProp = type.GetProperty("Status") ?? type.GetProperty("FinalStatus")
              ?? type.GetProperty("LeaveStatus"); 
                var idProp = type.GetProperty("Id");

                if (statusProp == null || idProp == null) continue;

                var status = statusProp.GetValue(item)?.ToString();
                var docIdObj = idProp.GetValue(item);

                if (docIdObj == null) continue;

                int docId = Convert.ToInt32(docIdObj);

                // ✅ FIX: normal contains (not dynamic)
                //if (!statuses.Contains(status))
                //    continue;
                if (!statuses.Any(s => s.Equals(status, StringComparison.OrdinalIgnoreCase)))
                    continue;

                // ✅ FIX: bring data to memory first
                bool exists = _context.NotificationQueue
                    .AsEnumerable()
                    .Any(n => n.DocumentId == docId && n.RuleId == rule.RuleId);

                if (exists) continue;

                var recipient = GetRecipient(item, rule);

                var notification = new NotificationQueue
                {
                    RuleId = rule.RuleId,
                    DocumentType = rule.DocumentType,
                    DocumentId = docId,
                    Message = $"{rule.DocumentType} {docId} is {status}",
                    RecipientId = Convert.ToInt32(recipient),
                    Status = "Pending",
                    CreatedDate = DateTime.Now
                };

                _context.NotificationQueue.Add(notification);
            }

            await _context.SaveChangesAsync();
        }

        // 🔥 Dynamic DbSet Resolver
        private dynamic GetDbSet(string documentType)
        {
            var prop = _context.GetType()
                .GetProperties()
                .FirstOrDefault(p => p.Name.Equals(documentType, StringComparison.OrdinalIgnoreCase));

            return prop?.GetValue(_context);
        }



        private string GetRecipient(object document, NotificationRule rule)
        {
            var type = document.GetType();

            if (rule.RecipientType == "15")
            {
                var prop = type.GetProperty("EmpCode"); // or UserId / ManagerId
                return prop?.GetValue(document)?.ToString();
            }
            //if (rule.RecipientType == "15")
            //{
            //    var prop = type.GetProperty("15");
            //    return prop?.GetValue(document)?.ToString();
            //}

            if (rule.RecipientType == "Employee")
            {
                var prop = type.GetProperty("EmpCode");
                return prop?.GetValue(document)?.ToString();
            }

            return "Super Admin";
        }
    }
}
