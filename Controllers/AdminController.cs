using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SitIn.Data;
using SitIn.Models;

namespace SitIn.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context) { _context = context; }

        private bool IsAdmin() => HttpContext.Session.GetString("Role") == "Admin";

        public IActionResult Dashboard()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            ViewBag.TotalStudents = _context.Students.Count(s => s.IdNumber != "admin");
            ViewBag.CurrentSitIns = _context.SitInRecords.Count(r => r.IsActive);
            ViewBag.TotalSitIns = _context.SitInRecords.Count();
            ViewBag.PendingReservations = _context.Reservations.Count(r => r.Status == "Pending");
            ViewBag.Announcements = _context.Announcements.OrderByDescending(a => a.PostedDate).ToList();
            ViewBag.LabRules = _context.LabRules.OrderBy(r => r.Order).ToList();

            // Statistics: sit-in count per course
            var sitInByReason = _context.SitInRecords
                .GroupBy(r => r.Reason)
                .Select(g => new { Reason = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();
            ViewBag.StatLabels = sitInByReason.Select(x => x.Reason).ToList();
            ViewBag.StatCounts = sitInByReason.Select(x => x.Count).ToList();

            return View();
        }

        // ── ANNOUNCEMENTS ──────────────────────────────────────
        public IActionResult Announcements()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var list = _context.Announcements.OrderByDescending(a => a.PostedDate).ToList();
            return View(list);
        }

        [HttpPost]
        public IActionResult PostAnnouncement(string content)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            if (!string.IsNullOrWhiteSpace(content))
            {
                _context.Announcements.Add(new Announcement { Content = content, PostedBy = "CCS Admin", PostedDate = DateTime.Now });
                _context.SaveChanges();
                TempData["Success"] = "Announcement posted!";
            }
            return RedirectToAction("Announcements");
        }

        [HttpPost]
        public IActionResult DeleteAnnouncement(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var a = _context.Announcements.Find(id);
            if (a != null) { _context.Announcements.Remove(a); _context.SaveChanges(); }
            return RedirectToAction("Announcements");
        }

        // ── LAB RULES ─────────────────────────────────────────
        public IActionResult LabRules()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var rules = _context.LabRules.OrderBy(r => r.Order).ToList();
            return View(rules);
        }

        [HttpPost]
        public IActionResult AddLabRule(string ruleText, int order)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            if (!string.IsNullOrWhiteSpace(ruleText))
            {
                _context.LabRules.Add(new LabRule { RuleText = ruleText, Order = order });
                _context.SaveChanges();
                TempData["Success"] = "Lab rule added!";
            }
            return RedirectToAction("LabRules");
        }

        [HttpPost]
        public IActionResult DeleteLabRule(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var r = _context.LabRules.Find(id);
            if (r != null) { _context.LabRules.Remove(r); _context.SaveChanges(); }
            return RedirectToAction("LabRules");
        }

        // ── FEEDBACK ──────────────────────────────────────────
        public IActionResult ViewFeedback()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var feedbacks = _context.Feedbacks
                .OrderByDescending(f => f.SubmittedAt)
                .ToList();
            return View(feedbacks);
        }

        // ── STUDENTS ──────────────────────────────────────────
        // ── STUDENTS LIST ─────────────────────────────────────
        public IActionResult Students(string? query, string? course, string? year, string? status)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");

            var allStudents = _context.Students
                .Where(s => s.IdNumber != "admin")
                .ToList();

            // Stats for cards
            ViewBag.TotalStudents   = allStudents.Count;
            ViewBag.ActiveNow       = allStudents.Count(s => s.IsCurrentlySittingIn);
            ViewBag.ZeroCredits     = allStudents.Count(s => s.SitInCredits <= 0);
            ViewBag.Courses         = allStudents.Select(s => s.Course).Distinct().OrderBy(c => c).ToList();
            ViewBag.Years           = allStudents.Select(s => s.YearLevel).Distinct().OrderBy(y => y).ToList();

            // Filters
            var filtered = allStudents.AsQueryable();
            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim().ToLower();
                filtered = filtered.Where(s =>
                    s.IdNumber.ToLower().Contains(q) ||
                    s.FirstName.ToLower().Contains(q) ||
                    s.LastName.ToLower().Contains(q) ||
                    (s.MiddleName != null && s.MiddleName.ToLower().Contains(q)) ||
                    s.Email.ToLower().Contains(q) ||
                    s.Course.ToLower().Contains(q));
            }
            if (!string.IsNullOrWhiteSpace(course))
                filtered = filtered.Where(s => s.Course == course);
            if (!string.IsNullOrWhiteSpace(year))
                filtered = filtered.Where(s => s.YearLevel == year);
            if (status == "active")
                filtered = filtered.Where(s => s.IsCurrentlySittingIn);
            else if (status == "inactive")
                filtered = filtered.Where(s => !s.IsCurrentlySittingIn);
            else if (status == "nocredits")
                filtered = filtered.Where(s => s.SitInCredits <= 0);

            // Per-student sit-in counts
            var sitInCounts = _context.SitInRecords
                .Where(r => r.TimeOut != null)
                .GroupBy(r => r.IdNumber)
                .ToDictionary(g => g.Key, g => g.Count());

            ViewBag.SitInCounts = sitInCounts;
            ViewBag.Query  = query;
            ViewBag.Course = course;
            ViewBag.Year   = year;
            ViewBag.Status = status;

            return View(filtered.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToList());
        }

        // ── Download Students as CSV ─────────────────────────────────────────────
        [HttpGet]
        public IActionResult DownloadStudentsCsv(string? query, string? course, string? year, string? status)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");

            var students = GetFilteredStudents(query, course, year, status);
            var sitInCounts = _context.SitInRecords
                .Where(r => r.TimeOut != null)
                .GroupBy(r => r.IdNumber)
                .ToDictionary(g => g.Key, g => g.Count());

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("ID Number,Last Name,First Name,Middle Name,Course,Year Level,Email,Address,Points,Sessions,Credits,Status");
            foreach (var s in students)
            {
                int sessions = sitInCounts.ContainsKey(s.IdNumber) ? sitInCounts[s.IdNumber] : 0;
                string statusStr = s.IsCurrentlySittingIn ? "Active" : "Inactive";
                sb.AppendLine($"\"{s.IdNumber}\",\"{s.LastName}\",\"{s.FirstName}\",\"{s.MiddleName ?? ""}\",\"{s.Course}\",\"{s.YearLevel}\",\"{s.Email}\",\"{s.Address ?? ""}\",{s.AccumulatedPoints},{sessions},{s.SitInCredits},{statusStr}");
            }

            var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv", $"students_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        // ── Download Students as PDF ─────────────────────────────────────────────
        [HttpGet]
        public IActionResult DownloadStudentsPdf(string? query, string? course, string? year, string? status)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");

            var students = GetFilteredStudents(query, course, year, status);
            var sitInCounts = _context.SitInRecords
                .Where(r => r.TimeOut != null)
                .GroupBy(r => r.IdNumber)
                .ToDictionary(g => g.Key, g => g.Count());

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'>");
            sb.AppendLine("<style>");
            sb.AppendLine("body{font-family:Arial,sans-serif;font-size:11px;margin:20px;}");
            sb.AppendLine("h2{color:#6f42c1;margin-bottom:4px;}");
            sb.AppendLine("p.meta{color:#666;font-size:10px;margin-bottom:12px;}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;}");
            sb.AppendLine("th{background:#6f42c1;color:#fff;padding:6px 8px;text-align:left;font-size:10px;}");
            sb.AppendLine("td{padding:5px 8px;border-bottom:1px solid #e0d8f8;vertical-align:middle;}");
            sb.AppendLine("tr:nth-child(even) td{background:#f5f0ff;}");
            sb.AppendLine(".badge-active{background:#198754;color:#fff;padding:2px 7px;border-radius:10px;font-size:9px;}");
            sb.AppendLine(".badge-inactive{background:#6c757d;color:#fff;padding:2px 7px;border-radius:10px;font-size:9px;}");
            sb.AppendLine("@media print{body{margin:10px;} @page{size:A4 landscape;margin:15mm;}}");
            sb.AppendLine("</style>");
            sb.AppendLine("<script>window.onload=function(){window.print();}</script>");
            sb.AppendLine("</head><body>");
            sb.AppendLine("<h2>CCS Laboratory — Student List</h2>");
            sb.AppendLine($"<p class='meta'>Generated: {DateTime.Now:MMMM dd, yyyy hh:mm tt} &nbsp;|&nbsp; Total: {students.Count} student(s)");
            if (!string.IsNullOrEmpty(query))  sb.Append($" &nbsp;|&nbsp; Search: <b>{System.Net.WebUtility.HtmlEncode(query)}</b>");
            if (!string.IsNullOrEmpty(course)) sb.Append($" &nbsp;|&nbsp; Course: <b>{System.Net.WebUtility.HtmlEncode(course)}</b>");
            if (!string.IsNullOrEmpty(year))   sb.Append($" &nbsp;|&nbsp; Year: <b>{System.Net.WebUtility.HtmlEncode(year)}</b>");
            if (!string.IsNullOrEmpty(status)) sb.Append($" &nbsp;|&nbsp; Status: <b>{System.Net.WebUtility.HtmlEncode(status)}</b>");
            sb.AppendLine("</p>");
            sb.AppendLine("<table><thead><tr>");
            sb.AppendLine("<th>#</th><th>ID Number</th><th>Full Name</th><th>Course</th><th>Year</th><th>Email</th><th>Address</th><th>Points</th><th>Sessions</th><th>Credits</th><th>Status</th>");
            sb.AppendLine("</tr></thead><tbody>");
            int row = 1;
            foreach (var s in students)
            {
                int sessions = sitInCounts.ContainsKey(s.IdNumber) ? sitInCounts[s.IdNumber] : 0;
                string badgeCls = s.IsCurrentlySittingIn ? "badge-active" : "badge-inactive";
                string statusStr = s.IsCurrentlySittingIn ? "Active" : "Inactive";
                sb.AppendLine($"<tr><td>{row++}</td><td><b>{System.Net.WebUtility.HtmlEncode(s.IdNumber)}</b></td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(s.FullName)}</td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(s.Course)}</td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(s.YearLevel)}</td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(s.Email)}</td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(s.Address ?? "—")}</td>");
                sb.AppendLine($"<td style='text-align:center'>{s.AccumulatedPoints}</td>");
                sb.AppendLine($"<td style='text-align:center'>{sessions}</td>");
                sb.AppendLine($"<td style='text-align:center'>{s.SitInCredits}</td>");
                sb.AppendLine($"<td><span class='{badgeCls}'>{statusStr}</span></td></tr>");
            }
            sb.AppendLine("</tbody></table></body></html>");

            var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/html", $"students_{DateTime.Now:yyyyMMdd_HHmm}.html");
        }

        // ── Shared filter helper ─────────────────────────────────────────────────
        private List<Student> GetFilteredStudents(string? query, string? course, string? year, string? status)
        {
            var all = _context.Students.Where(s => s.IdNumber != "admin").AsQueryable();
            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim().ToLower();
                all = all.Where(s =>
                    s.IdNumber.ToLower().Contains(q) ||
                    s.FirstName.ToLower().Contains(q) ||
                    s.LastName.ToLower().Contains(q) ||
                    (s.MiddleName != null && s.MiddleName.ToLower().Contains(q)) ||
                    s.Email.ToLower().Contains(q) ||
                    s.Course.ToLower().Contains(q));
            }
            if (!string.IsNullOrWhiteSpace(course)) all = all.Where(s => s.Course == course);
            if (!string.IsNullOrWhiteSpace(year))   all = all.Where(s => s.YearLevel == year);
            if (status == "active")    all = all.Where(s => s.IsCurrentlySittingIn);
            else if (status == "inactive")  all = all.Where(s => !s.IsCurrentlySittingIn);
            else if (status == "nocredits") all = all.Where(s => s.SitInCredits <= 0);
            return all.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToList();
        }

        [HttpPost]
        public IActionResult DeleteStudent(string id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var student = _context.Students.Find(id);
            if (student != null && student.IdNumber != "admin")
            {
                _context.Students.Remove(student);
                _context.SaveChanges();
                TempData["Success"] = $"Student {student.FullName} has been removed.";
            }
            return RedirectToAction("Students");
        }

        [HttpGet]
        public IActionResult Search(string? query)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            List<Student> results = new();
            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim().ToLower();
                results = _context.Students
                    .Where(s => s.IdNumber != "admin" &&
                        (s.IdNumber.ToLower().Contains(q) ||
                         s.FirstName.ToLower().Contains(q) ||
                         s.LastName.ToLower().Contains(q) ||
                         s.Course.ToLower().Contains(q) ||
                         s.Email.ToLower().Contains(q)))
                    .ToList();
            }
            ViewBag.Query = query;
            return View(results);
        }

        public IActionResult CurrentSitIn()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var active = _context.SitInRecords
                .Include(r => r.Student)
                .Where(r => r.IsActive)
                .OrderByDescending(r => r.TimeIn)
                .ToList();
            var activeIds = active.Select(r => r.Id).ToList();
            var awardedIds = new HashSet<int>(
                _context.PointRecords
                    .Where(p => activeIds.Contains(p.SitInRecordId))
                    .Select(p => p.SitInRecordId)
            );
            ViewBag.AwardedIds = awardedIds;
            return View(active);
        }

        [HttpPost]
        public IActionResult ForceSitOut(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var record = _context.SitInRecords.Find(id);
            if (record != null && record.IsActive)
            {
                record.TimeOut = DateTime.Now;
                record.IsActive = false;
                _context.Update(record);
                var student = _context.Students.Find(record.IdNumber);
                if (student != null)
                {
                    if (student.SitInCredits > 0) student.SitInCredits--;
                    student.IsCurrentlySittingIn = false;
                    _context.Update(student);
                }
                _context.SaveChanges();
                TempData["Success"] = "Student has been sat out.";
            }
            return RedirectToAction("CurrentSitIn");
        }

        /// <summary>
        /// Admin awards 1 point to a currently sitting-in student.
        /// Every 3 accumulated points automatically converts to +1 SitInCredit.
        /// </summary>
        [HttpPost]
        public IActionResult AddPoint(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");

            var record = _context.SitInRecords.Find(id);
            if (record == null || !record.IsActive)
            {
                TempData["Error"] = "Sit-in record not found or already inactive.";
                return RedirectToAction("CurrentSitIn");
            }

            // Prevent duplicate point for the same sit-in session
            bool alreadyAwarded = _context.PointRecords.Any(p => p.SitInRecordId == id);
            if (alreadyAwarded)
            {
                TempData["Error"] = "A point has already been awarded for this session.";
                return RedirectToAction("CurrentSitIn");
            }

            var student = _context.Students.Find(record.IdNumber);
            if (student == null)
            {
                TempData["Error"] = "Student not found.";
                return RedirectToAction("CurrentSitIn");
            }

            // Award the point
            _context.PointRecords.Add(new PointRecord
            {
                IdNumber = record.IdNumber,
                SitInRecordId = id,
                AwardedAt = DateTime.Now
            });

            student.AccumulatedPoints++;

            // Every 3 points → convert to +1 SitInCredit
            if (student.AccumulatedPoints % 3 == 0)
            {
                student.SitInCredits++;
                TempData["Success"] = $"Point awarded! {student.FullName} now has {student.AccumulatedPoints} points — converted to +1 session credit! (Total credits: {student.SitInCredits})";
            }
            else
            {
                int remaining = 3 - (student.AccumulatedPoints % 3);
                TempData["Success"] = $"Point awarded to {student.FullName}! Total points: {student.AccumulatedPoints} ({remaining} more point(s) needed for a free session).";
            }

            _context.Update(student);
            _context.SaveChanges();

            return RedirectToAction("CurrentSitIn");
        }

        public IActionResult Statistics()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");

            var sitInByReason = _context.SitInRecords
                .GroupBy(r => r.Reason)
                .Select(g => new { Reason = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();

            ViewBag.TotalStudents = _context.Students.Count(s => s.IdNumber != "admin");
            ViewBag.CurrentSitIns = _context.SitInRecords.Count(r => r.IsActive);
            ViewBag.TotalSitIns = _context.SitInRecords.Count();
            ViewBag.StatLabels = sitInByReason.Select(x => x.Reason).ToList();
            ViewBag.StatCounts = sitInByReason.Select(x => x.Count).ToList();

            return View();
        }

        public IActionResult SitInRecords(string? query)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var records = _context.SitInRecords.OrderByDescending(r => r.TimeIn).AsQueryable();
            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim().ToLower();
                records = records.Where(r =>
                    r.IdNumber.ToLower().Contains(q) ||
                    r.FullName.ToLower().Contains(q) ||
                    r.Course.ToLower().Contains(q));
            }
            ViewBag.Query = query;
            return View(records.ToList());
        }

        // ── Download Sit-In Records as CSV ───────────────────────────────────────
        [HttpGet]
        public IActionResult DownloadSitInRecordsCsv(string? query)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");

            var records = _context.SitInRecords.OrderByDescending(r => r.TimeIn).AsQueryable();
            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim().ToLower();
                records = records.Where(r =>
                    r.IdNumber.ToLower().Contains(q) ||
                    r.FullName.ToLower().Contains(q) ||
                    r.Course.ToLower().Contains(q));
            }

            var list = records.ToList();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("ID Number,Full Name,Course,Year Level,Room,Reason,Time In,Time Out,Status");
            foreach (var r in list)
            {
                string timeOut = r.TimeOut.HasValue ? r.TimeOut.Value.ToString("MM/dd/yyyy hh:mm tt") : "";
                string status = r.IsActive ? "Active" : "Done";
                sb.AppendLine($"\"{r.IdNumber}\",\"{r.FullName}\",\"{r.Course}\",\"{r.YearLevel}\",\"{r.Room ?? ""}\",\"{r.Reason}\",\"{r.TimeIn:MM/dd/yyyy hh:mm tt}\",\"{timeOut}\",\"{status}\"");
            }

            var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv", $"sitin_records_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        // ── Download Sit-In Records as PDF ───────────────────────────────────────
        [HttpGet]
        public IActionResult DownloadSitInRecordsPdf(string? query)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");

            var records = _context.SitInRecords.OrderByDescending(r => r.TimeIn).AsQueryable();
            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim().ToLower();
                records = records.Where(r =>
                    r.IdNumber.ToLower().Contains(q) ||
                    r.FullName.ToLower().Contains(q) ||
                    r.Course.ToLower().Contains(q));
            }

            var list = records.ToList();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'>");
            sb.AppendLine("<style>");
            sb.AppendLine("body{font-family:Arial,sans-serif;font-size:11px;margin:20px;}");
            sb.AppendLine("h2{color:#6f42c1;margin-bottom:4px;}");
            sb.AppendLine("p.meta{color:#666;font-size:10px;margin-bottom:12px;}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;}");
            sb.AppendLine("th{background:#6f42c1;color:#fff;padding:6px 8px;text-align:left;font-size:10px;}");
            sb.AppendLine("td{padding:5px 8px;border-bottom:1px solid #e0d8f8;vertical-align:middle;}");
            sb.AppendLine("tr:nth-child(even) td{background:#f5f0ff;}");
            sb.AppendLine(".badge-active{background:#198754;color:#fff;padding:2px 7px;border-radius:10px;font-size:9px;}");
            sb.AppendLine(".badge-done{background:#6c757d;color:#fff;padding:2px 7px;border-radius:10px;font-size:9px;}");
            sb.AppendLine("@media print{body{margin:10px;} @page{size:A4 landscape;margin:15mm;}}");
            sb.AppendLine("</style>");
            sb.AppendLine("<script>window.onload=function(){window.print();}</script>");
            sb.AppendLine("</head><body>");
            sb.AppendLine("<h2>CCS Laboratory — Sit-In Records</h2>");
            sb.Append($"<p class='meta'>Generated: {DateTime.Now:MMMM dd, yyyy hh:mm tt} &nbsp;|&nbsp; Total: {list.Count} record(s)");
            if (!string.IsNullOrEmpty(query)) sb.Append($" &nbsp;|&nbsp; Filter: <b>{System.Net.WebUtility.HtmlEncode(query)}</b>");
            sb.AppendLine("</p>");
            sb.AppendLine("<table><thead><tr>");
            sb.AppendLine("<th>#</th><th>ID Number</th><th>Full Name</th><th>Course</th><th>Year</th><th>Room</th><th>Reason</th><th>Time In</th><th>Time Out</th><th>Status</th>");
            sb.AppendLine("</tr></thead><tbody>");
            int row = 1;
            foreach (var r in list)
            {
                string timeOut = r.TimeOut.HasValue ? r.TimeOut.Value.ToString("hh:mm tt") : "—";
                string badgeCls = r.IsActive ? "badge-active" : "badge-done";
                string statusStr = r.IsActive ? "Active" : "Done";
                sb.AppendLine($"<tr><td>{row++}</td><td><b>{System.Net.WebUtility.HtmlEncode(r.IdNumber)}</b></td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.FullName)}</td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.Course)}</td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.YearLevel)}</td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.Room ?? "—")}</td>");
                sb.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(r.Reason)}</td>");
                sb.AppendLine($"<td>{r.TimeIn:MM/dd/yyyy hh:mm tt}</td>");
                sb.AppendLine($"<td>{timeOut}</td>");
                sb.AppendLine($"<td><span class='{badgeCls}'>{statusStr}</span></td></tr>");
            }
            sb.AppendLine("</tbody></table></body></html>");

            var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/html", $"sitin_records_{DateTime.Now:yyyyMMdd_HHmm}.html");
        }

        public IActionResult EditStudent(string id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var student = _context.Students.Find(id);
            if (student == null) return NotFound();
            var model = new EditProfileModel
            {
                IdNumber = student.IdNumber, FirstName = student.FirstName,
                LastName = student.LastName, MiddleName = student.MiddleName,
                Course = student.Course, YearLevel = student.YearLevel,
                Email = student.Email, Address = student.Address,
                ExistingProfilePicture = student.ProfilePicture
            };
            return View(model);
        }

        [HttpPost]
        public IActionResult EditStudent(EditProfileModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            ModelState.Remove("NewPassword"); ModelState.Remove("ConfirmNewPassword"); ModelState.Remove("ProfilePicture");
            if (!ModelState.IsValid) return View(model);
            var student = _context.Students.Find(model.IdNumber);
            if (student == null) return NotFound();
            student.FirstName = model.FirstName; student.LastName = model.LastName;
            student.MiddleName = model.MiddleName; student.Course = model.Course;
            student.YearLevel = model.YearLevel; student.Email = model.Email; student.Address = model.Address;
            if (!string.IsNullOrWhiteSpace(model.NewPassword)) student.Password = model.NewPassword;
            _context.Update(student); _context.SaveChanges();
            TempData["Success"] = "Student profile updated.";
            return RedirectToAction("Search");
        }

        // ── RESERVATIONS ──────────────────────────────────────
        public IActionResult Reservations()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var reservations = _context.Reservations
                .OrderByDescending(r => r.RequestedAt)
                .ToList();
            var rooms = new[] { "524", "526", "528", "530", "542", "544" };
            ViewBag.Rooms = rooms;
            var approvedReservations = _context.Reservations.Where(r => r.Status == "Approved").ToList();
            ViewBag.ApprovedReservations = approvedReservations;
            // Active sit-ins (walk-in students currently in a room/PC)
            var activeSitIns = _context.SitInRecords
                .Where(r => r.IsActive && r.Room != null && r.PcNumber != null)
                .ToList();
            ViewBag.ActiveSitIns = activeSitIns;
            ViewBag.PendingCount = _context.Reservations.Count(r => r.Status == "Pending");
            // Admin-set PC overrides
            var pcOverrides = _context.PcOverrides.ToList();
            ViewBag.PcOverrides = System.Text.Json.JsonSerializer.Serialize(
                pcOverrides.Select(o => new { room = o.Room, pc = o.PcNumber, status = o.Status })
            );
            return View(reservations);
        }

        [HttpPost]
        public IActionResult SetPcStatus(string room, string pc, string status)
        {
            if (!IsAdmin()) return Json(new { success = false });
            var allowed = new[] { "Free", "Reserved", "Walk-in", "Maintenance" };
            if (!allowed.Contains(status)) return Json(new { success = false, message = "Invalid status." });

            var existing = _context.PcOverrides.FirstOrDefault(o => o.Room == room && o.PcNumber == pc);
            if (status == "Free")
            {
                // Remove override — Free is the default
                if (existing != null) { _context.PcOverrides.Remove(existing); _context.SaveChanges(); }
            }
            else
            {
                if (existing == null)
                {
                    _context.PcOverrides.Add(new Models.PcOverride { Room = room, PcNumber = pc, Status = status, UpdatedAt = DateTime.Now });
                }
                else
                {
                    existing.Status = status;
                    existing.UpdatedAt = DateTime.Now;
                    _context.PcOverrides.Update(existing);
                }
                _context.SaveChanges();
            }
            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult ApproveReservation(int id, string? adminRemarks)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var res = _context.Reservations.Find(id);
            if (res != null && res.Status == "Pending")
            {
                res.Status = "Approved";
                res.AdminRemarks = adminRemarks;
                res.DecidedAt = DateTime.Now;
                _context.Update(res);
                _context.SaveChanges();
                TempData["Success"] = $"Reservation for {res.FullName} approved.";
            }
            return RedirectToAction("Reservations");
        }

        [HttpPost]
        public IActionResult RejectReservation(int id, string? adminRemarks)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");
            var res = _context.Reservations.Find(id);
            if (res != null && res.Status == "Pending")
            {
                res.Status = "Rejected";
                res.AdminRemarks = adminRemarks;
                res.DecidedAt = DateTime.Now;
                _context.Update(res);
                _context.SaveChanges();
                TempData["Info"] = $"Reservation for {res.FullName} rejected.";
            }
            return RedirectToAction("Reservations");
        }

        // ── LEADERBOARD ───────────────────────────────────────
        public IActionResult Leaderboard()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Login");

            var students = _context.Students
                .Where(s => s.IdNumber != "admin")
                .ToList();

            var sitInRecords = _context.SitInRecords
                .Where(r => r.TimeOut != null)
                .ToList();

            // Max values for normalization
            double maxPoints = students.Any() ? (double)students.Max(s => s.AccumulatedPoints) : 1;
            double maxHours = 1;
            double maxTasks = 1;

            // Per-student stats
            var stats = students.Select(s =>
            {
                var completed = sitInRecords.Where(r => r.IdNumber == s.IdNumber).ToList();
                double hours = completed
                    .Where(r => r.TimeOut.HasValue)
                    .Sum(r => (r.TimeOut!.Value - r.TimeIn).TotalHours);
                int tasks = completed.Count;
                return new { Student = s, Hours = hours, Tasks = tasks };
            }).ToList();

            if (stats.Any())
            {
                maxHours = stats.Max(x => x.Hours) > 0 ? stats.Max(x => x.Hours) : 1;
                maxTasks = stats.Max(x => x.Tasks) > 0 ? stats.Max(x => x.Tasks) : 1;
            }

            // Score = 60% points + 20% hours + 20% tasks (all normalized 0-100)
            var leaderboard = stats.Select(x =>
            {
                double pointsScore = maxPoints > 0 ? (x.Student.AccumulatedPoints / maxPoints) * 100 : 0;
                double hoursScore  = maxHours  > 0 ? (x.Hours / maxHours) * 100 : 0;
                double tasksScore  = maxTasks  > 0 ? (x.Tasks / maxTasks) * 100 : 0;
                double total = (pointsScore * 0.60) + (hoursScore * 0.20) + (tasksScore * 0.20);
                return new
                {
                    x.Student,
                    x.Hours,
                    x.Tasks,
                    PointsScore  = Math.Round(pointsScore  * 0.60, 2),
                    HoursScore   = Math.Round(hoursScore   * 0.20, 2),
                    TasksScore   = Math.Round(tasksScore   * 0.20, 2),
                    TotalScore   = Math.Round(total, 2)
                };
            })
            .OrderByDescending(x => x.TotalScore)
            .ToList();

            // Pass as ViewBag list of anonymous-ish objects via a ViewModel tuple
            ViewBag.Leaderboard = leaderboard.Select((x, i) => new
            {
                Rank         = i + 1,
                IdNumber     = x.Student.IdNumber,
                FullName     = x.Student.FullName,
                Course       = x.Student.Course,
                YearLevel    = x.Student.YearLevel,
                ProfilePic   = x.Student.ProfilePicture,
                Points       = x.Student.AccumulatedPoints,
                Hours        = Math.Round(x.Hours, 1),
                Tasks        = x.Tasks,
                PointsScore  = x.PointsScore,
                HoursScore   = x.HoursScore,
                TasksScore   = x.TasksScore,
                TotalScore   = x.TotalScore
            }).ToList<dynamic>();

            return View();
        }

        public IActionResult Logout() { HttpContext.Session.Clear(); return RedirectToAction("Login", "Login"); }
    }
}
