using Microsoft.AspNetCore.Mvc;
using SitIn.Models;
using SitIn.Data;

namespace SitIn.Controllers
{
    public class RegisterController : Controller
    {
        private readonly AppDbContext _context;

        public RegisterController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (HttpContext.Session.GetString("UserId") != null)
                return RedirectToAction("Dashboard", "User");
            return View();
        }

        [HttpPost]
        public IActionResult Register(Student model)
        {

            ModelState.Remove("ConfirmPassword");
            ModelState.Remove("SitInCredits");
            ModelState.Remove("ProfilePicture");
            ModelState.Remove("IsCurrentlySittingIn");

            if (!ModelState.IsValid)
                return View(model);

            var existingUser = _context.Students
                .FirstOrDefault(s => s.IdNumber == model.IdNumber || s.Email == model.Email);

            if (existingUser != null)
            {
                ViewBag.Error = "An account with this ID Number or Email already exists.";
                return View(model);
            }

            model.SitInCredits = 30;
            model.IsCurrentlySittingIn = false;

            _context.Students.Add(model);
            _context.SaveChanges();

            TempData["Success"] = "Registration successful! Please log in.";
            return RedirectToAction("Login", "Login");
        }
    }
}
