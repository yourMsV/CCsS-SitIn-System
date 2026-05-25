using Microsoft.AspNetCore.Mvc;
using SitIn.Models;
using SitIn.Data;
using System.Linq;

namespace SitIn.Controllers
{
    public class LoginController : Controller
    {
        private readonly AppDbContext _context;

        public LoginController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetString("UserId") != null)
                return RedirectToAction("Dashboard", "User");
            return View();
        }

        [HttpPost]
        public IActionResult Login(LoginModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Check for admin
            if (model.IdNumber == "admin" && model.Password == "admin123")
            {
                HttpContext.Session.SetString("UserId", "admin");
                HttpContext.Session.SetString("Role", "Admin");
                HttpContext.Session.SetString("UserName", "Admin");
                return RedirectToAction("Dashboard", "Admin");
            }

            var user = _context.Students
                .FirstOrDefault(u => u.IdNumber == model.IdNumber && u.Password == model.Password);

            if (user != null)
            {
                HttpContext.Session.SetString("UserId", user.IdNumber);
                HttpContext.Session.SetString("Role", "Student");
                HttpContext.Session.SetString("UserName", user.FullName);
                return RedirectToAction("Dashboard", "User");
            }

            ModelState.AddModelError("", "Invalid ID Number or Password.");
            return View(model);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Login");
        }
    }
}
