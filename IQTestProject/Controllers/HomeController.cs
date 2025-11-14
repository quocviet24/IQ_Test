using System.Diagnostics;
using System.Security.Claims;
using IQTestProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IQTestProject.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IqtestDbContext _context;

        public HomeController(ILogger<HomeController> logger, IqtestDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            // Lấy danh sách 10 bài test gần nhất đã hoàn thành
            var recentTests = _context.Tests
                .Where(t => t.Completed == true)
                .OrderByDescending(t => t.EndTime)
                .Take(10)
                .Select(t => new
                {
                    FullName = t.User.FullName ?? t.User.Username,
                    Score = t.Score,
                    TimeTaken = t.EndTime - t.StartTime
                })
                .ToList();

            // Kiểm tra login bằng Session và lấy điểm cao nhất
            int? highestScore = null;
            var userId = HttpContext.Session.GetInt32("UserID");
            var isLoggedIn = userId.HasValue && HttpContext.Session.GetString("Username") != null; // Kiểm tra cả UserID và Username

            if (isLoggedIn)
            {
                highestScore = _context.Tests
                    .Where(t => t.UserId == userId.Value && t.Completed == true)
                    .Max(t => (int?)t.Score);
            }

            ViewBag.RecentTests = recentTests;
            ViewBag.HighestScore = highestScore;
            ViewBag.IsLoggedIn = isLoggedIn; // Đảm bảo IsLoggedIn phản ánh đúng trạng thái
            return View();
        }


        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}