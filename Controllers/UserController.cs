using Microsoft.AspNetCore.Mvc;
using SitIn.Data;
using SitIn.Models;

namespace SitIn.Controllers
{
    public class UserController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public UserController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private Student? GetCurrentUser()
        {
            var id = HttpContext.Session.GetString("UserId");
            if (id == null) return null;
            return _context.Students.FirstOrDefault(s => s.IdNumber == id);
        }

        private IActionResult RequireLogin() => RedirectToAction("Login", "Login");

        public IActionResult Dashboard()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            ViewBag.Announcements = _context.Announcements.OrderByDescending(a => a.PostedDate).Take(5).ToList();
            ViewBag.LabRules = _context.LabRules.OrderBy(r => r.Order).ToList();
            return View(user);
        }

        public IActionResult EditProfile()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            var model = new EditProfileModel
            {
                IdNumber = user.IdNumber, FirstName = user.FirstName, LastName = user.LastName,
                MiddleName = user.MiddleName, Course = user.Course, YearLevel = user.YearLevel,
                Email = user.Email, Address = user.Address, ExistingProfilePicture = user.ProfilePicture
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> EditProfile(EditProfileModel model)
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            ModelState.Remove("NewPassword"); ModelState.Remove("ConfirmNewPassword"); ModelState.Remove("ProfilePicture");
            if (!ModelState.IsValid) { model.ExistingProfilePicture = user.ProfilePicture; return View(model); }
            if (model.ProfilePicture != null && model.ProfilePicture.Length > 0)
            {
                var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsDir);
                var fileName = $"{user.IdNumber}_{Path.GetRandomFileName()}{Path.GetExtension(model.ProfilePicture.FileName)}";
                var filePath = Path.Combine(uploadsDir, fileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await model.ProfilePicture.CopyToAsync(stream);
                user.ProfilePicture = "/uploads/" + fileName;
            }
            user.FirstName = model.FirstName; user.LastName = model.LastName; user.MiddleName = model.MiddleName;
            user.Course = model.Course; user.YearLevel = model.YearLevel; user.Email = model.Email; user.Address = model.Address;
            if (!string.IsNullOrWhiteSpace(model.NewPassword)) user.Password = model.NewPassword;
            _context.Update(user); _context.SaveChanges();
            HttpContext.Session.SetString("UserName", user.FullName);
            TempData["Success"] = "Profile updated successfully!";
            return RedirectToAction("Dashboard");
        }

        public IActionResult SitIn()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            if (user.IsCurrentlySittingIn) { TempData["Info"] = "You are already currently sitting in."; return RedirectToAction("Dashboard"); }
            if (user.SitInCredits <= 0) { TempData["Error"] = "You have no remaining sit-in credits."; return RedirectToAction("Dashboard"); }
            return View(user);
        }

        [HttpPost]
        public IActionResult SitIn(string reason, string room, string pcNumber)
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            if (string.IsNullOrWhiteSpace(reason)) { TempData["Error"] = "Please provide a reason."; return View(user); }
            if (string.IsNullOrWhiteSpace(room)) { TempData["Error"] = "Please select a room."; return View(user); }
            if (user.SitInCredits <= 0) { TempData["Error"] = "No remaining credits."; return RedirectToAction("Dashboard"); }
            if (user.IsCurrentlySittingIn) { TempData["Info"] = "Already sitting in."; return RedirectToAction("Dashboard"); }

            _context.SitInRecords.Add(new SitInRecord
            {
                IdNumber = user.IdNumber, FullName = user.FullName, Course = user.Course,
                YearLevel = user.YearLevel, Reason = reason, Room = room,
                PcNumber = string.IsNullOrWhiteSpace(pcNumber) ? null : pcNumber,
                TimeIn = DateTime.Now, IsActive = true
            });
            user.IsCurrentlySittingIn = true;
            _context.Update(user);
            _context.SaveChanges();
            TempData["Success"] = $"You are now sitting in at Room {room}!";
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public IActionResult SitOut()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            var activeRecord = _context.SitInRecords
                .Where(r => r.IdNumber == user.IdNumber && r.IsActive)
                .OrderByDescending(r => r.TimeIn).FirstOrDefault();
            if (activeRecord != null) { activeRecord.TimeOut = DateTime.Now; activeRecord.IsActive = false; _context.Update(activeRecord); }
            if (user.SitInCredits > 0) user.SitInCredits--;
            user.IsCurrentlySittingIn = false;
            _context.Update(user); _context.SaveChanges();
            TempData["Success"] = $"Sit-out recorded. Remaining credits: {user.SitInCredits}";
            return RedirectToAction("Dashboard");
        }

        public IActionResult History()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            var records = _context.SitInRecords
                .Where(r => r.IdNumber == user.IdNumber)
                .OrderByDescending(r => r.TimeIn).ToList();
            // load feedbacks for this student
            var feedbackIds = _context.Feedbacks.Where(f => f.IdNumber == user.IdNumber).Select(f => f.SitInRecordId).ToHashSet();
            ViewBag.FeedbackIds = feedbackIds;
            ViewBag.User = user;
            return View(records);
        }

        public IActionResult Notifications()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            ViewBag.User = user;
            ViewBag.Announcements = _context.Announcements.OrderByDescending(a => a.PostedDate).ToList();
            return View();
        }

        public IActionResult Reservation()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            var myReservations = _context.Reservations
                .Where(r => r.IdNumber == user.IdNumber)
                .OrderByDescending(r => r.RequestedAt)
                .ToList();
            ViewBag.MyReservations = myReservations;
            ViewBag.User = user;
            return View(user);
        }

        [HttpPost]
        public IActionResult SubmitReservation(string room, string pcNumber, string reason, DateTime reservationDate, string timeSlot)
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();

            if (string.IsNullOrWhiteSpace(room) || string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(timeSlot) || reservationDate == default)
            {
                TempData["Error"] = "Please fill in all required fields.";
                return RedirectToAction("Reservation");
            }

            if (reservationDate.Date < DateTime.Today)
            {
                TempData["Error"] = "Reservation date cannot be in the past.";
                return RedirectToAction("Reservation");
            }

            // Check for duplicate pending reservation on same day/room/timeslot
            bool duplicate = _context.Reservations.Any(r =>
                r.IdNumber == user.IdNumber &&
                r.ReservationDate.Date == reservationDate.Date &&
                r.Room == room &&
                r.TimeSlot == timeSlot &&
                r.Status == "Pending");

            if (duplicate)
            {
                TempData["Error"] = "You already have a pending reservation for that room, date, and time slot.";
                return RedirectToAction("Reservation");
            }

            _context.Reservations.Add(new SitIn.Models.Reservation
            {
                IdNumber = user.IdNumber,
                FullName = user.FullName,
                Course = user.Course,
                YearLevel = user.YearLevel,
                Room = room,
                PcNumber = string.IsNullOrWhiteSpace(pcNumber) ? "Any" : pcNumber,
                Reason = reason,
                ReservationDate = reservationDate,
                TimeSlot = timeSlot,
                Status = "Pending",
                RequestedAt = DateTime.Now
            });
            _context.SaveChanges();
            TempData["Success"] = "Reservation request submitted! Please wait for admin approval.";
            return RedirectToAction("Reservation");
        }

        [HttpPost]
        public IActionResult CancelReservation(int id)
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            var res = _context.Reservations.Find(id);
            if (res != null && res.IdNumber == user.IdNumber && res.Status == "Pending")
            {
                _context.Reservations.Remove(res);
                _context.SaveChanges();
                TempData["Success"] = "Reservation cancelled.";
            }
            return RedirectToAction("Reservation");
        }

        public IActionResult Rewards()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();
            var pointRecords = _context.PointRecords
                .Where(p => p.IdNumber == user.IdNumber)
                .OrderByDescending(p => p.AwardedAt)
                .ToList();
            ViewBag.PointRecords = pointRecords;
            return View(user);
        }

        public IActionResult Leaderboard()
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();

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

            var leaderboard = stats.Select(x =>
            {
                double ps = maxPoints > 0 ? (x.Student.AccumulatedPoints / maxPoints) * 100 : 0;
                double hs = maxHours  > 0 ? (x.Hours / maxHours) * 100 : 0;
                double ts = maxTasks  > 0 ? (x.Tasks / maxTasks) * 100 : 0;
                double total = (ps * .60) + (hs * .20) + (ts * .20);
                return new
                {
                    x.Student, x.Hours, x.Tasks,
                    TotalScore  = Math.Round(total, 2),
                    PointsScore = Math.Round(ps * .60, 2),
                    HoursScore  = Math.Round(hs * .20, 2),
                    TasksScore  = Math.Round(ts * .20, 2)
                };
            })
            .OrderByDescending(x => x.TotalScore)
            .ToList();

            ViewBag.Leaderboard = leaderboard.Select((x, i) => new
            {
                Rank        = i + 1,
                IdNumber    = x.Student.IdNumber,
                FullName    = x.Student.FullName,
                Course      = x.Student.Course,
                YearLevel   = x.Student.YearLevel,
                ProfilePic  = x.Student.ProfilePicture,
                Points      = x.Student.AccumulatedPoints,
                Hours       = Math.Round(x.Hours, 1),
                Sessions    = x.Tasks,
                PointsScore = x.PointsScore,
                HoursScore  = x.HoursScore,
                TasksScore  = x.TasksScore,
                TotalScore  = x.TotalScore,
                IsCurrentUser = x.Student.IdNumber == user.IdNumber
            }).ToList<dynamic>();

            ViewBag.User = user;
            return View(user);
        }

        // Feedback
        [HttpPost]
        public IActionResult SubmitFeedback(int sitInRecordId, string message, int rating)
        {
            var user = GetCurrentUser();
            if (user == null) return RequireLogin();

            // Check record belongs to this user
            var record = _context.SitInRecords.Find(sitInRecordId);
            if (record == null || record.IdNumber != user.IdNumber)
                return RedirectToAction("History");

            // Prevent duplicate
            if (_context.Feedbacks.Any(f => f.SitInRecordId == sitInRecordId))
            {
                TempData["Error"] = "You already submitted feedback for this session.";
                return RedirectToAction("History");
            }

            _context.Feedbacks.Add(new Feedback
            {
                SitInRecordId = sitInRecordId, IdNumber = user.IdNumber,
                FullName = user.FullName, Message = message,
                Rating = rating, SubmittedAt = DateTime.Now
            });
            record.HasFeedback = true;
            _context.Update(record);
            _context.SaveChanges();
            TempData["Success"] = "Thank you for your feedback!";
            return RedirectToAction("History");
        }
    }
}
