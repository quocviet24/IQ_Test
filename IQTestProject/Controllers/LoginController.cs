using IQTestProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace NewsManagementSystem.Controllers
{
    public class LoginController : Controller
    {
        private readonly IqtestDbContext _context;

        public LoginController(IqtestDbContext context)
        {
            _context = context;
        }

        public IActionResult Login()
        {
            return View();
        }

        public IActionResult Logout()
        {
            // Xóa các key cụ thể liên quan đến user
            HttpContext.Session.Remove("UserID");
            HttpContext.Session.Remove("Username");
            HttpContext.Session.Remove("Role");

            // Không dùng HttpContext.Session.Clear() để giữ lại các dữ liệu khác như TestConfig
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(User model)
        {
            // Kiểm tra trong database
            var user = _context.Users
                .Include(x => x.Accounts)
                .FirstOrDefault(u => u.Username == model.Username && u.PasswordHash == model.PasswordHash);

            if (user == null)
            {
                ViewBag.Message = "Sai tài khoản hoặc mật khẩu!";
                return View(model);
            }

            var account = user.Accounts.FirstOrDefault(); // Lấy tài khoản đầu tiên
            if (account != null && account.Status == "Banned")
            {
                ViewBag.Message = "Tài khoản này đã bị vô hiệu hóa!";
                return View(model);
            }
                
            // Lưu thông tin đăng nhập vào Session
            HttpContext.Session.SetInt32("UserID", user.UserId);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("Role", user.Role);

            return RedirectToAction("Index", "Home");
        }
    }
}
