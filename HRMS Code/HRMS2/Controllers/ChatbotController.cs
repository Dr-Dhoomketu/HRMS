using HRMS2.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

namespace HRMS2.Controllers
{
    [Authorize]
    public class ChatbotController : Controller
    {
        private readonly HRMSDbContext _db;
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _http;

        public ChatbotController(HRMSDbContext db, IConfiguration config, IHttpClientFactory http)
        {
            _db = db;
            _config = config;
            _http = http;
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Ask([FromBody] ChatRequest req)
        {
            if (string.IsNullOrWhiteSpace(req?.Message))
                return Json(new { reply = "Please type something." });

            // Session stores user.Id (primary key)
            var userId = HttpContext.Session.GetInt32("UserID");

            // Fallback: look up by Username from claims
            if (userId == null)
            {
                var username = User.Identity?.Name;
                if (!string.IsNullOrEmpty(username))
                {
                    var u = await _db.Users.FirstOrDefaultAsync(x => x.Username == username);
                    if (u != null) userId = u.Id;
                }
            }

            if (userId == null)
                return Json(new { reply = "Session expired — please refresh the page and try again." });

            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return Json(new { reply = "User not found." });

            var today = DateTime.Today;
            var q = req.Message.ToLower();

            // ── Step 1: Gather context from DB ────────────────────
            var contextBuilder = new StringBuilder();
            contextBuilder.AppendLine($"Today's date: {today:dd MMM yyyy}");
            contextBuilder.AppendLine($"Logged-in user: {user.Name} (username: {user.Username}, role: {user.RoleName})");

            // Find the logged-in employee
            var me = await _db.Employees
                .Include(e => e.EmploymentDetails).ThenInclude(ed => ed.Department)
                .Include(e => e.EmploymentDetails).ThenInclude(ed => ed.Designation)
                .FirstOrDefaultAsync(e => e.EmployeeCode == user.Username);

            if (me != null)
            {
                contextBuilder.AppendLine($"\nLogged-in employee details:");
                contextBuilder.AppendLine($"  Name: {me.GetFullName()}, Code: {me.EmployeeCode}");
                contextBuilder.AppendLine($"  Department: {me.EmploymentDetails?.Department?.DepartmentName ?? "N/A"}");
                contextBuilder.AppendLine($"  Designation: {me.EmploymentDetails?.Designation?.DesignationName ?? "N/A"}");
                contextBuilder.AppendLine($"  Phone: {me.CountryCode} {me.ContactNumber}, Email: {me.WorkEmail ?? me.PersonalEmail}");
                contextBuilder.AppendLine($"  Status: {me.Status}");
            }

            // ── Attendance (today + recent) ──
            if (ContainsAny(q, "punch", "attend", "present", "absent", "check in", "check out", "in time", "out time"))
            {
                // Self attendance
                if (me != null)
                {
                    var myAtt = await _db.Attendance
                        .Where(a => a.EmployeeId == me.Id && a.ADate.Date == today)
                        .FirstOrDefaultAsync();
                    contextBuilder.AppendLine($"\nMy attendance today ({today:dd MMM}):");
                    if (myAtt != null)
                        contextBuilder.AppendLine($"  Status: {myAtt.Status}, In: {myAtt.InTime}, Out: {myAtt.OutTime}, Hours: {myAtt.TotalWorkingHours}");
                    else
                        contextBuilder.AppendLine("  No attendance record found for today.");
                }

                // Named employee attendance
                var namedEmp = await ExtractAndFindEmployee(q, new[] { "punch", "punched", "attend", "present", "absent", "has", "did", "is", "today", "in", "out", "check" });
                if (namedEmp != null && (me == null || namedEmp.Id != me.Id))
                {
                    var theirAtt = await _db.Attendance
                        .Where(a => a.EmployeeId == namedEmp.Id && a.ADate.Date == today)
                        .FirstOrDefaultAsync();
                    contextBuilder.AppendLine($"\n{namedEmp.GetFullName()}'s attendance today:");
                    if (theirAtt != null)
                        contextBuilder.AppendLine($"  Status: {theirAtt.Status}, In: {theirAtt.InTime}, Out: {theirAtt.OutTime}");
                    else
                        contextBuilder.AppendLine($"  No record found.");
                }
            }

            // ── Notifications ──
            if (ContainsAny(q, "notification", "announcement", "message", "alert", "hr notif"))
            {
                if (me != null)
                {
                    var notifs = await _db.Notifications
                        .Where(n => n.EmployeeId == me.Id.ToString())
                        .OrderByDescending(n => n.CreatedOn).Take(5).ToListAsync();
                    contextBuilder.AppendLine($"\nMy recent notifications ({notifs.Count}):");
                    foreach (var n in notifs)
                        contextBuilder.AppendLine($"  [{n.CreatedOn:dd MMM, hh:mm tt}] {n.Title}: {n.Message} (Type: {n.ActionType})");

                    if (!notifs.Any()) contextBuilder.AppendLine("  No notifications found.");
                }
            }

            // ── Leave ──
            if (ContainsAny(q, "leave", "balance", "vacation", "holiday", "time off", "applied"))
            {
                if (me != null)
                {
                    var leaves = await _db.LeaveApply
                        .Where(l => l.EmployeeID == me.Id)
                        .OrderByDescending(l => l.StartDate).Take(5).ToListAsync();
                    var approved = leaves.Count(l => l.ApprovalStatus == "Approved");
                    var pending = leaves.Count(l => l.ApprovalStatus == "Pending");
                    var rejected = leaves.Count(l => l.ApprovalStatus == "Rejected");
                    contextBuilder.AppendLine($"\nMy leave applications (recent 5): Approved={approved}, Pending={pending}, Rejected={rejected}");
                    foreach (var l in leaves)
                        contextBuilder.AppendLine($"  {l.LeaveTypeName} | {l.StartDate:dd MMM} - {l.EndDate:dd MMM} | {l.ApprovalStatus} | Reason: {l.Reason}");
                }
            }

            // ── Contact / employee info ──
            if (ContainsAny(q, "contact", "phone", "email", "mobile", "who is", "tell me about", "details of", "employee info"))
            {
                var namedEmp = await ExtractAndFindEmployee(q,
                    new[] { "contact", "phone", "email", "mobile", "number", "of", "for", "who", "is", "tell", "me", "about", "employee", "info", "details", "?" });
                if (namedEmp != null)
                {
                    await _db.Entry(namedEmp).Reference(e => e.EmploymentDetails).LoadAsync();
                    if (namedEmp.EmploymentDetails != null)
                    {
                        await _db.Entry(namedEmp.EmploymentDetails).Reference(e => e.Department).LoadAsync();
                        await _db.Entry(namedEmp.EmploymentDetails).Reference(e => e.Designation).LoadAsync();
                    }
                    contextBuilder.AppendLine($"\nEmployee info for {namedEmp.GetFullName()}:");
                    contextBuilder.AppendLine($"  Code: {namedEmp.EmployeeCode}, Phone: {namedEmp.CountryCode}{namedEmp.ContactNumber}");
                    contextBuilder.AppendLine($"  Email: {namedEmp.WorkEmail ?? namedEmp.PersonalEmail}");
                    contextBuilder.AppendLine($"  Dept: {namedEmp.EmploymentDetails?.Department?.DepartmentName}, Designation: {namedEmp.EmploymentDetails?.Designation?.DesignationName}");
                    contextBuilder.AppendLine($"  Joined: {namedEmp.EmploymentDetails?.DateOfJoining}, Status: {namedEmp.Status}");
                }
            }

            // ── Payroll / salary ──
            if (ContainsAny(q, "salary", "payroll", "pay", "slip", "ctc", "breakup"))
            {
                if (me != null)
                {
                    var breakup = await _db.EmployeeSalaryBreakups
                        .Where(s => s.EmployeeId == me.Id)
                        .OrderByDescending(s => s.BreakupFromDate).Take(5).ToListAsync();
                    contextBuilder.AppendLine($"\nSalary breakup for {me.GetFullName()} (recent):");
                    foreach (var s in breakup)
                        contextBuilder.AppendLine($"  {s.Name}: {s.Amount} ({s.BreakupFromDate})");
                    if (!breakup.Any()) contextBuilder.AppendLine("  No salary data found.");
                }
            }

            // ── Team / department ──
            if (ContainsAny(q, "team", "department", "colleague", "who is in my team", "my team"))
            {
                if (me?.EmploymentDetails?.DepartmentId != null)
                {
                    var teammates = await _db.Employees
                        .Include(e => e.EmploymentDetails)
                        .Where(e => e.EmploymentDetails.DepartmentId == me.EmploymentDetails.DepartmentId
                                    && e.Status == "Active" && e.Id != me.Id)
                        .Take(10).ToListAsync();
                    contextBuilder.AppendLine($"\nMy team ({me.EmploymentDetails?.Department?.DepartmentName ?? "dept"}):");
                    foreach (var t in teammates)
                        contextBuilder.AppendLine($"  {t.GetFullName()} ({t.EmployeeCode}) - {t.WorkEmail}");
                    if (!teammates.Any()) contextBuilder.AppendLine("  No other teammates found.");
                }
            }

            // ── Holidays ──
            if (ContainsAny(q, "holiday", "public holiday", "upcoming holiday", "next holiday"))
            {
                var holidays = await _db.HolidayMasters
                    .Where(h => h.HolidayFromDate >= today)
                    .OrderBy(h => h.HolidayFromDate).Take(5).ToListAsync();
                contextBuilder.AppendLine($"\nUpcoming holidays:");
                foreach (var h in holidays)
                    contextBuilder.AppendLine($"  {h.HolidayFromDate:dd MMM yyyy} - {h.HolidayTitle}");
                if (!holidays.Any()) contextBuilder.AppendLine("  No upcoming holidays found.");
            }

            // ── Overtime ──
            if (ContainsAny(q, "overtime", "ot", "extra hours"))
            {
                if (me != null)
                {
                    var ots = await _db.OverTime
                        .Where(o => o.EmployeeId == me.Id)
                        .OrderByDescending(o => o.OverTimeDate).Take(5).ToListAsync();
                    contextBuilder.AppendLine($"\nMy overtime (recent 5):");
                    foreach (var o in ots)
                        contextBuilder.AppendLine($"  {o.OverTimeDate:dd MMM}: {o.OverTimeHours}hrs, Status: {o.Status}");
                    if (!ots.Any()) contextBuilder.AppendLine("  No overtime records.");
                }
            }

            // ── Pending approvals ──
            if (ContainsAny(q, "pending", "approval", "approve", "waiting"))
            {
                if (me != null)
                {
                    var pending = await _db.LeaveApply
                        .Where(l => l.EmployeeID == me.Id && l.ApprovalStatus == "Pending")
                        .Take(5).ToListAsync();
                    contextBuilder.AppendLine($"\nPending approvals for me:");
                    foreach (var p in pending)
                        contextBuilder.AppendLine($"  {p.LeaveTypeName} | {p.StartDate:dd MMM} - {p.EndDate:dd MMM} | Reason: {p.Reason}");
                    if (!pending.Any()) contextBuilder.AppendLine("  No pending approvals.");
                }
            }

            // ── Step 2: Build prompt and call Gemini ─────────────
            // Always add some general context even if no keyword matched
            if (contextBuilder.ToString().Split('\n').Length < 6 && me != null)
            {
                var recentNotifs = await _db.Notifications
                    .Where(n => n.EmployeeId == me.Id.ToString())
                    .OrderByDescending(n => n.CreatedOn).Take(3).ToListAsync();
                contextBuilder.AppendLine($"\nRecent notifications ({recentNotifs.Count}):");
                foreach (var n in recentNotifs)
                    contextBuilder.AppendLine($"  [{n.CreatedOn:dd MMM}] {n.Title}: {n.Message}");

                var todayAtt = await _db.Attendance
                    .FirstOrDefaultAsync(a => a.EmployeeId == me.Id && a.ADate.Date == today);
                contextBuilder.AppendLine($"\nToday's attendance: {(todayAtt != null ? $"Status={todayAtt.Status}, In={todayAtt.InTime}, Out={todayAtt.OutTime}" : "No record")}");
            }
            var systemPrompt = $@"You are a friendly, helpful HR assistant chatbot for an HRMS (Human Resource Management System) called ValueHR. 
You respond in a natural, conversational, human-like tone — warm but professional. Keep answers concise and clear.
Never say you are an AI or mention Gemini. Just act like a smart HR assistant.
Use the following real data from the HRMS database to answer the user's question accurately:

--- HRMS DATA ---
{contextBuilder}
--- END DATA ---

If the data is empty or not found, say so kindly. Do not make up data.
Format responses clearly. Use line breaks for readability. For lists use bullet points (•).";

            var reply = await CallGemini(systemPrompt, req.Message);
            return Json(new { reply });
        }

        private async Task<string> CallGemini(string systemPrompt, string userMessage)
        {
            var apiKey = _config["Gemini:ApiKey"];
            if (string.IsNullOrEmpty(apiKey) || apiKey == "YOUR_GEMINI_API_KEY_HERE")
                return "⚠️ Gemini API key not configured in appsettings.json.";

            var client = _http.CreateClient();
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash-8b:generateContent?key={apiKey}";

            var body = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = systemPrompt + "\n\nUser question: " + userMessage }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.7,
                    maxOutputTokens = 500
                }
            };

            var json = JsonSerializer.Serialize(body);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var resp = await client.PostAsync(url, content);
                var raw = await resp.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;

                // Handle API error response
                if (root.TryGetProperty("error", out var errEl))
                {
                    var errMsg = errEl.TryGetProperty("message", out var m) ? m.GetString() : "Unknown error";
                    if (errMsg != null && (errMsg.Contains("quota") || errMsg.Contains("RESOURCE_EXHAUSTED") || errMsg.Contains("exceeded")))
                        return "⚠️ AI is temporarily busy due to rate limits. Please try again in a minute.";
                    return $"⚠️ API issue: {errMsg}";
                }

                // Parse candidates safely
                if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                    return "I couldn't generate a response. Please try again.";

                var candidate = candidates[0];
                if (!candidate.TryGetProperty("content", out var contentEl))
                    return "Empty response from AI.";

                if (!contentEl.TryGetProperty("parts", out var parts) || parts.GetArrayLength() == 0)
                    return "Empty response from AI.";

                var text = parts[0].TryGetProperty("text", out var textEl) ? textEl.GetString() ?? "" : "";

                // Convert markdown bold **text** → <b>text</b>
                text = System.Text.RegularExpressions.Regex.Replace(text, @"\*\*(.+?)\*\*", "<b>$1</b>");
                // Convert markdown bullets
                text = System.Text.RegularExpressions.Regex.Replace(text, @"^\* ", "• ", System.Text.RegularExpressions.RegexOptions.Multiline);
                text = System.Text.RegularExpressions.Regex.Replace(text, @"^- ", "• ", System.Text.RegularExpressions.RegexOptions.Multiline);
                // Convert newlines to <br/>
                text = text.Replace("\n\n", "<br/><br/>").Replace("\n", "<br/>");

                return string.IsNullOrWhiteSpace(text) ? "I don't have enough data to answer that." : text;
            }
            catch (Exception)
            {
                return "⚠️ Something went wrong. Please try again.";
            }
        }

        private static bool ContainsAny(string q, params string[] keywords)
            => keywords.Any(k => q.Contains(k, StringComparison.OrdinalIgnoreCase));

        private async Task<HRMS2.Models.Employee?> ExtractAndFindEmployee(string q, string[] stopWords)
        {
            var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                         .Where(w => !stopWords.Contains(w.ToLower()))
                         .ToArray();
            var name = string.Join(" ", words).Trim();
            if (string.IsNullOrWhiteSpace(name) || name.Length < 2) return null;

            return await _db.Employees
                .Where(e => e.Status == "Active" && (
                    (e.FirstName + " " + e.LastName).ToLower().Contains(name.ToLower()) ||
                    e.FirstName.ToLower().Contains(name.ToLower()) ||
                    (e.LastName != null && e.LastName.ToLower().Contains(name.ToLower())) ||
                    (e.EmployeeCode != null && e.EmployeeCode.ToLower() == name.ToLower())))
                .FirstOrDefaultAsync();
        }
    }

    public class ChatRequest
    {
        public string Message { get; set; } = "";
    }
}
