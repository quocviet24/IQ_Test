using Microsoft.AspNetCore.Mvc;
using IQTestProject.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;

public class AccountManagementController : Controller
{
    private readonly IqtestDbContext _context;

    public AccountManagementController(IqtestDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        var role = HttpContext.Session.GetString("Role");
        if (role != "Maneger")
        {
            return RedirectToAction("Index", "Home");
        }

        //.Where(a => a.User != null && a.User.Role != "Maneger")
        var accounts = _context.Accounts
            .Include(a => a.User)
            .OrderBy(a => a.User != null ? a.User.Username : "No User")
            .ToList();
        return View(accounts);
    }

    [HttpPost]
    public IActionResult ToggleStatus(int accountId)
    {
        var role = HttpContext.Session.GetString("Role");
        if (role != "Maneger")
        {
            return Json(new { success = false, message = "Bạn không có quyền thực hiện hành động này" });
        }

        var account = _context.Accounts.FirstOrDefault(a => a.AccountId == accountId);
        if (account == null)
        {
            return Json(new { success = false, message = "Không tìm thấy account" });
        }

        account.Status = account.Status == "Active" ? "Banned" : "Active";
        _context.SaveChanges();

        return Json(new
        {
            success = true,
            message = account.Status == "Active" ? "Đã kích hoạt tài khoản" : "Đã vô hiệu hóa tài khoản",
            status = account.Status
        });
    }

    public IActionResult ViewHistory(int accountId)
    {
        var role = HttpContext.Session.GetString("Role");
        if (role != "Maneger")
        {
            return RedirectToAction("Index", "Home");
        }

        var account = _context.Accounts
            .Include(a => a.User)
            .FirstOrDefault(a => a.AccountId == accountId);
        if (account == null)
        {
            return NotFound();
        }

        if (account.UserId == null)
        {
            ViewBag.Message = "Account này không liên kết với user nào.";
            return View(new List<Test>());
        }

        var tests = _context.Tests
            .Where(t => t.UserId == account.UserId && t.Completed == true)
            .OrderByDescending(t => t.EndTime)
            .ToList();

        ViewBag.Account = account;
        ViewBag.User = account.User;
        ViewBag.TestCount = tests.Count;
        ViewBag.AverageScore = tests.Any() ? tests.Average(t => t.Score) : 0;

        return View(tests);
    }

    // Action mới để xóa bài kiểm tra
    [HttpPost]
    public IActionResult DeleteTest(int testId)
    {
        var role = HttpContext.Session.GetString("Role");
        if (role != "Maneger")
        {
            return Json(new { success = false, message = "Bạn không có quyền thực hiện hành động này" });
        }

        var test = _context.Tests
            .Include(t => t.TestQuestions) // Include để xóa cả TestQuestions liên quan
            .FirstOrDefault(t => t.TestId == testId);

        if (test == null)
        {
            return Json(new { success = false, message = "Không tìm thấy bài kiểm tra" });
        }

        // Xóa các TestQuestions liên quan trước
        _context.TestQuestions.RemoveRange(test.TestQuestions);
        // Xóa bài kiểm tra
        _context.Tests.Remove(test);
        _context.SaveChanges();

        return Json(new { success = true, message = "Đã xóa bài kiểm tra thành công" });
    }
}