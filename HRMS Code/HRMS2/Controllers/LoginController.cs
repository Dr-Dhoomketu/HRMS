
//using HRMS2.Data;
//using Microsoft.AspNetCore.Authentication;
//using Microsoft.AspNetCore.Authentication.Cookies;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using System.Security.Claims;

//namespace HRMS2.Controllers
//{
//    public class LoginController : Controller
//    {
//        private readonly HRMSDbContext _context;
//        public LoginController(HRMSDbContext context)
//        {
//            _context = context;
//        }
//        public IActionResult Login()
//        {
//            return View();
//        }

//        //[HttpPost]
//        //public IActionResult Login(string username, string password)
//        //{
//        //    if (username == "admin" && password == "admin@123")
//        //    {
//        //        // Redirect to Home page
//        //        return RedirectToAction("Index", "Home");
//        //    }
//        //    else
//        //    {
//        //        ViewBag.ErrorMessage = "Invalid username or password";
//        //        return View();
//        //    }
//        //}

//        [HttpPost]
//        public async Task<IActionResult> Login(string username, string password)
//        {
//            var user = _context.Users
//                .Include(u => u.Role) // include role
//                .FirstOrDefault(u => u.Username == username && u.Password == password);

//            if (user != null)
//            {
//                var claims = new List<Claim>
//                {
//                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
//                    new Claim(ClaimTypes.Name, user.Username),
//                    new Claim("RoleId", user.RoleId.ToString()),
//                    new Claim(ClaimTypes.Role, user.Role.RoleName)
//                };

//                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
//                var principal = new ClaimsPrincipal(identity);

//                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

//                return RedirectToAction("Index", "Home");
//            }

//            ViewBag.ErrorMessage = "Invalid username or password";
//            return View();
//        }
//        public async Task<IActionResult> Logout()
//        {
//            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
//            return RedirectToAction("Login", "Login");
//        }

//        public async Task<IActionResult> AccessDenied()
//        {
//            return View();
//        }
//    }
//}


using HRMS2.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HRMS2.Controllers
{
    public class LoginController : Controller
    {
        private readonly HRMSDbContext _context;
        public LoginController(HRMSDbContext context) => _context = context;

        public IActionResult Login()
        {
            ViewBag.ErrorMessage = TempData["ErrorMessage"];
            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            Console.WriteLine($"Login attempt for user: {username}");

            var user = _context.Users
                .Include(u => u.Role)
                .FirstOrDefault(u => u.Username == username && u.Password == password);

            if (user == null)
            {
                Console.WriteLine("User not found or password incorrect");
                ViewBag.ErrorMessage = "Invalid username or password.";
                return View();
            }


            //if (user.IsTemporary == 1 && user.TempValidTill.HasValue && DateTime.Now > user.TempValidTill.Value)
            //{
            //    ViewBag.ErrorMessage = "Your temporary account has expired. Please contact the administrator.";
            //    return View();
            //}

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("RoleId", user.RoleId.ToString()),
                new Claim(ClaimTypes.Role, user.Role.RoleName)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            HttpContext.Session.SetInt32("RoleID", user.RoleId);
            HttpContext.Session.SetInt32("UserID", user.Id);

            return RedirectToAction("Index", "Home");
        }
        [HttpPost]
        public async Task<IActionResult> ResetPassword(string Username, string NewPassword, string ConfirmPassword)
        {
            if (NewPassword != ConfirmPassword)
            {
                TempData["ErrorMessage"] = "Password & Confirm Password do not match!";
                return RedirectToAction("Login");
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.Username == Username);

            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found!";
                return RedirectToAction("Login");
            }

            user.Password = NewPassword;
            user.ModifiedDate = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Password reset successfully! Please sign in.";
            return RedirectToAction("Login");
        }

        //[HttpPost]
        //public async Task<IActionResult> ResetPassword(string fp_username, string newPassword, string confirmPassword)
        //{
        //    if (newPassword != confirmPassword)
        //    {
        //        TempData["ErrorMessage"] = "Password & Confirm Password do not match!";
        //        return RedirectToAction("Login");
        //    }

        //    var user = _context.Users.FirstOrDefault(x => x.UserID == fp_username);
        //    if (user == null)
        //    {
        //        TempData["ErrorMessage"] = "User not found!";
        //        return RedirectToAction("Login");
        //    }

        //    user.Password = newPassword;
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Password reset successfully! Please sign in.";
        //    return RedirectToAction("Login");
        //}

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}

