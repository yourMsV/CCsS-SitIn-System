using Microsoft.AspNetCore.Mvc;
using SitIn.Data;

namespace SitIn.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        public HomeController(AppDbContext context) { _context = context; }

        public IActionResult Index()
        {
            var role = HttpContext.Session.GetString("Role");
            if (role == "Admin") return RedirectToAction("Dashboard", "Admin");
            if (role == "Student") return RedirectToAction("Dashboard", "User");

            ViewBag.Leaderboard = GetTopStudents();
            return View();
        }

        [HttpGet]
        public IActionResult LeaderboardData()
        {
            return Json(GetTopStudents());
        }

        private List<dynamic> GetTopStudents()
        {
            var students = _context.Students.Where(s => s.IdNumber != "admin").ToList();
            var sitInRecords = _context.SitInRecords.Where(r => r.TimeOut != null).ToList();

            double maxPoints = students.Any() ? (double)students.Max(s => s.AccumulatedPoints) : 1;

            var stats = students.Select(s =>
            {
                var completed = sitInRecords.Where(r => r.IdNumber == s.IdNumber).ToList();
                double hours = completed.Where(r => r.TimeOut.HasValue)
                    .Sum(r => (r.TimeOut!.Value - r.TimeIn).TotalHours);
                int tasks = completed.Count;
                return new { Student = s, Hours = hours, Tasks = tasks };
            }).ToList();

            double maxHours = stats.Any() && stats.Max(x => x.Hours) > 0 ? stats.Max(x => x.Hours) : 1;
            double maxTasks = stats.Any() && stats.Max(x => x.Tasks) > 0 ? stats.Max(x => x.Tasks) : 1;

            return stats.Select(x =>
            {
                double ps = maxPoints > 0 ? (x.Student.AccumulatedPoints / maxPoints) * 100 : 0;
                double hs = maxHours  > 0 ? (x.Hours / maxHours) * 100 : 0;
                double ts = maxTasks  > 0 ? (x.Tasks / maxTasks) * 100 : 0;
                return new { x.Student, x.Hours, x.Tasks, TotalScore = Math.Round((ps * .60) + (hs * .20) + (ts * .20), 2) };
            })
            .OrderByDescending(x => x.TotalScore)
            .Take(10)
            .Select((x, i) => (dynamic)new
            {
                Rank       = i + 1,
                FullName   = x.Student.FullName,
                Course     = x.Student.Course,
                ProfilePic = x.Student.ProfilePicture,
                Points     = x.Student.AccumulatedPoints,
                Sessions   = x.Tasks,
                Score      = x.TotalScore
            })
            .ToList();
        }
    }
}

