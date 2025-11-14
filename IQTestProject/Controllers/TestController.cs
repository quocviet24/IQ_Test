using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using IQTestProject.Models;
using Newtonsoft.Json; 
using Microsoft.AspNetCore.Http;
using IQTestProject.Services; // Để dùng Session

namespace IQTestProject.Controllers
{
    public class TestController : Controller
    {
        private readonly IqtestDbContext _context;

        public TestController(IqtestDbContext context)
        {
            _context = context;
        }

        public IActionResult Start()
        {
            // Lấy cấu hình từ Session, nếu không có thì dùng mặc định
            var configJson = HttpContext.Session.GetString("TestConfig");
            var config = string.IsNullOrEmpty(configJson)
                ? new TestConfig()
                : JsonConvert.DeserializeObject<TestConfig>(configJson);

            // Lấy tất cả câu hỏi từ database và xáo trộn ngẫu nhiên
            var allQuestions = _context.Questions
                .Include(q => q.QuestionOptions)
                .OrderBy(q => Guid.NewGuid()) // Xáo trộn danh sách ngay từ đầu
                .ToList();
            var selectedQuestions = new List<Question>();

            // 1. Tính số câu hỏi cần cho từng độ khó dựa trên TotalQuestions
            var difficultyCounts = config.DifficultyDistribution
                .ToDictionary(kv => kv.Key, kv => (int)(config.TotalQuestions * kv.Value));

            // 2. Lấy câu hỏi theo CategoryDistribution (nếu có) và tuân theo DifficultyDistribution
            var categoryFilter = config.CategoryDistribution.Where(kv => kv.Value > 0).ToList();
            foreach (var category in categoryFilter)
            {
                foreach (var difficulty in difficultyCounts)
                {
                    // Số câu cần cho độ khó này trong danh mục này
                    int categoryDifficultyCount = (int)(category.Value * config.DifficultyDistribution[difficulty.Key]);
                    if (categoryDifficultyCount > 0) // Chỉ lấy nếu số câu > 0
                    {
                        var categoryDifficultyQuestions = allQuestions
                            .Where(q => q.Category == category.Key && q.Difficulty == difficulty.Key)
                            .Take(categoryDifficultyCount) // Không cần OrderBy nữa vì đã xáo trộn trước
                            .ToList();

                        selectedQuestions.AddRange(categoryDifficultyQuestions);
                        allQuestions.RemoveAll(q => categoryDifficultyQuestions.Contains(q));
                    }
                }
            }

            // 3. Tính số câu hỏi còn thiếu
            int totalCategoryQuestions = selectedQuestions.Count;
            int remainingQuestions = config.TotalQuestions - totalCategoryQuestions;

            // 4. Nếu chưa đủ số câu, bổ sung từ các câu hỏi còn lại theo DifficultyDistribution
            if (remainingQuestions > 0)
            {
                var remainingQuestionsList = new List<Question>();
                foreach (var difficulty in difficultyCounts)
                {
                    // Số câu còn cần cho độ khó này
                    int requiredCount = difficulty.Value - selectedQuestions.Count(q => q.Difficulty == difficulty.Key);
                    if (requiredCount > 0)
                    {
                        var difficultyQuestions = allQuestions
                            .Where(q => q.Difficulty == difficulty.Key)
                            .Take(requiredCount) // Không cần OrderBy vì đã xáo trộn trước
                            .ToList();

                        remainingQuestionsList.AddRange(difficultyQuestions);
                        allQuestions.RemoveAll(q => difficultyQuestions.Contains(q));
                    }
                }

                // 5. Nếu vẫn chưa đủ số câu, lấy ngẫu nhiên từ danh sách còn lại
                if (remainingQuestionsList.Count < remainingQuestions)
                {
                    var extraCount = remainingQuestions - remainingQuestionsList.Count;
                    var extraQuestions = allQuestions
                        .Take(extraCount) // Không cần OrderBy vì đã xáo trộn trước
                        .ToList();
                    remainingQuestionsList.AddRange(extraQuestions);
                }

                selectedQuestions.AddRange(remainingQuestionsList);
            }

            // 6. Kiểm tra đủ số câu hỏi chưa
            if (selectedQuestions.Count < config.TotalQuestions)
            {
                return NotFound("Không có đủ câu hỏi để tạo bài kiểm tra theo cấu hình.");
            }

            // Tạo bài test
            int? userIdSession = HttpContext.Session.GetInt32("UserID");
            var test = new Test
            {
                UserId = userIdSession,
                StartTime = DateTime.Now,
                Completed = false
            };

            _context.Tests.Add(test);
            _context.SaveChanges();

            foreach (var question in selectedQuestions)
            {
                _context.TestQuestions.Add(new TestQuestion
                {
                    TestId = test.TestId,
                    QuestionId = question.QuestionId
                });
            }

            _context.SaveChanges();

            return RedirectToAction("DoTest", new { testId = test.TestId });
        }

        [HttpGet]
        public IActionResult ConfigureTest()
        {
            var configJson = HttpContext.Session.GetString("TestConfig");
            Console.WriteLine($"Retrieved from Session: {configJson}"); // Debug
            var config = string.IsNullOrEmpty(configJson)
                ? new TestConfig()
                : JsonConvert.DeserializeObject<TestConfig>(configJson);

            return View(config);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfigureTest(TestConfig config)
        {
            if (ModelState.IsValid)
            {
                // 1. Kiểm tra tổng số câu hỏi không vượt quá 30
                if (config.TotalQuestions > 30)
                {
                    ModelState.AddModelError("TotalQuestions", "Tổng số câu hỏi không được vượt quá 30.");
                    return View(config);
                }

                // 2. Kiểm tra tổng số câu hỏi không nhỏ hơn 1
                if (config.TotalQuestions < 1)
                {
                    ModelState.AddModelError("TotalQuestions", "Tổng số câu hỏi phải ít nhất là 1.");
                    return View(config);
                }

                // 3. Kiểm tra thời gian làm bài không nhỏ hơn 60 giây
                if (config.TimeLimit < 60)
                {
                    ModelState.AddModelError("TimeLimit", "Thời gian làm bài phải ít nhất là 60 giây.");
                    return View(config);
                }

                // 4. Kiểm tra tổng tỷ lệ độ khó phải bằng 1 (100%)
                double totalDifficulty = config.DifficultyDistribution.Values.Sum();
                if (Math.Abs(totalDifficulty - 1.0) > 0.01)
                {
                    ModelState.AddModelError("", "Tổng tỷ lệ độ khó phải bằng 100%.");
                    return View(config);
                }

                // 5. Kiểm tra tỷ lệ độ khó không âm
                if (config.DifficultyDistribution.Any(kv => kv.Value < 0))
                {
                    ModelState.AddModelError("", "Tỷ lệ độ khó không được là số âm.");
                    return View(config);
                }

                // 6. Kiểm tra giá trị âm trong CategoryDistribution
                if (config.CategoryDistribution.Any(kv => kv.Value < 0))
                {
                    ModelState.AddModelError("", "Số câu hỏi theo danh mục không được là số âm.");
                    return View(config);
                }

                // 7. Kiểm tra tổng số câu theo danh mục không vượt quá TotalQuestions
                int totalCategoryQuestions = config.CategoryDistribution.Values.Sum();
                if (totalCategoryQuestions > config.TotalQuestions && totalCategoryQuestions > 0)
                {
                    ModelState.AddModelError("", "Tổng số câu theo danh mục không được vượt quá tổng số câu hỏi.");
                    return View(config);
                }

                // Lưu cấu hình vào Session
                HttpContext.Session.SetString("TestConfig", JsonConvert.SerializeObject(config));
                TempData["SuccessMessage"] = "Cấu hình đã được cập nhật thành công.";
                return RedirectToAction("ConfigureTest");
            }

            return View(config);
        }

        public IActionResult DoTest(int testId)
        {
            var test = _context.Tests
                .Include(t => t.TestQuestions)
                .ThenInclude(tq => tq.Question)
                .ThenInclude(q => q.QuestionOptions)
                .FirstOrDefault(t => t.TestId == testId);

            if (test == null)
            {
                return NotFound("Bài kiểm tra không tồn tại.");
            }

            // Lấy TestConfig từ Session
            var configJson = HttpContext.Session.GetString("TestConfig");
            var config = string.IsNullOrEmpty(configJson)
                ? new TestConfig() // Mặc định nếu không có
                : JsonConvert.DeserializeObject<TestConfig>(configJson);

            // Truyền TimeLimit qua ViewBag
            ViewBag.TimeLimit = config.TimeLimit;

            return View(test);
        }

        [HttpPost]
        public IActionResult Submit(int testId, Dictionary<int, int> answers)
        {
            var test = _context.Tests
                .Include(t => t.TestQuestions)
                .ThenInclude(tq => tq.Question)
                .ThenInclude(q => q.QuestionOptions)
                .FirstOrDefault(t => t.TestId == testId);

            if (test == null)
            {
                return NotFound("Bài kiểm tra không tồn tại.");
            }

            int correctAnswers = 0;
            foreach (var tq in test.TestQuestions)
            {
                if (answers.TryGetValue(tq.QuestionId ?? 0, out int selectedOptionId))
                {
                    var selectedOption = tq.Question.QuestionOptions.FirstOrDefault(opt => opt.OptionId == selectedOptionId);
                    var correctOption = tq.Question.QuestionOptions.FirstOrDefault(opt => opt.IsCorrect);

                    tq.UserAnswer = selectedOption?.OptionText ?? "Không trả lời";
                    tq.IsCorrect = selectedOption != null && correctOption != null && selectedOption.OptionId == correctOption.OptionId;

                    if (tq.IsCorrect == true)
                    {
                        correctAnswers++;
                    }
                }
                else
                {
                    tq.UserAnswer = "Không trả lời";
                    tq.IsCorrect = false;
                }
            }

            test.Score = CalculateIQ(correctAnswers, test.TestQuestions.Count);
            test.Completed = true;
            test.EndTime = DateTime.Now;

            _context.SaveChanges();

            return RedirectToAction("Result", new { testId = test.TestId });
        }

        [HttpPost]
        public IActionResult DeleteIncompleteTest(int testId)
        {
            var test = _context.Tests
                .Include(t => t.TestQuestions)
                .FirstOrDefault(t => t.TestId == testId && t.Completed == false);

            if (test == null)
            {
                return Json(new { success = false, message = "Bài kiểm tra không tồn tại hoặc đã hoàn thành." });
            }

            _context.TestQuestions.RemoveRange(test.TestQuestions);
            _context.Tests.Remove(test);
            _context.SaveChanges();

            return Json(new { success = true, message = "Đã xóa bài kiểm tra." });
        }

        private int CalculateIQ(int correctAnswers, int totalQuestions)
        {
            const double mean = 100.0;
            const double stdDev = 15.0;
            double zScore = (correctAnswers - (totalQuestions / 2.0)) / (totalQuestions / 6.0);
            int iq = (int)Math.Round(mean + zScore * stdDev);
            return iq;
        }

        public IActionResult Result(int testId)
        {
            var test = _context.Tests
                .Include(t => t.TestQuestions)
                .ThenInclude(tq => tq.Question)
                .ThenInclude(q => q.QuestionOptions) // Thêm Include cho QuestionOptions
                .FirstOrDefault(t => t.TestId == testId);

            if (test == null)
            {
                return NotFound("Bài kiểm tra không tồn tại.");
            }

            return View(test);
        }

        public IActionResult History()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Login");
            }
            var tests = _context.Tests
                .Where(t => t.UserId == userId && t.Completed == true)
                .OrderByDescending(t => t.EndTime)
                .ToList();

            if (!tests.Any())
            {
                ViewBag.Message = "Bạn chưa hoàn thành bài kiểm tra nào.";
            }

            return View(tests);
        }
    }
}