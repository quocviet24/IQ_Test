using Microsoft.AspNetCore.Mvc;
using IQTestProject.Models;
using Microsoft.EntityFrameworkCore;

namespace IQTestProject.Controllers
{
    public class QuestionController : Controller
    {
        private readonly IqtestDbContext _context;

        public QuestionController(IqtestDbContext context)
        {
            _context = context;
        }

        public IActionResult Read(string difficulty = null, string category = null, int page = 1)
        {
            // Lấy danh sách câu hỏi và áp dụng bộ lọc nếu có
            var questionsQuery = _context.Questions.Include(q => q.QuestionOptions).AsQueryable();

            if (!string.IsNullOrEmpty(difficulty))
            {
                questionsQuery = questionsQuery.Where(q => q.Difficulty == difficulty);
            }

            if (!string.IsNullOrEmpty(category))
            {
                questionsQuery = questionsQuery.Where(q => q.Category == category);
            }

            // Tổng số câu hỏi
            int totalQuestions = questionsQuery.Count();
            int pageSize = 50; // Số câu hỏi mỗi trang
            int totalPages = (int)Math.Ceiling(totalQuestions / (double)pageSize);

            // Đảm bảo page nằm trong khoảng hợp lệ
            page = Math.Max(1, Math.Min(page, totalPages));

            // Lấy dữ liệu cho trang hiện tại
            var questions = questionsQuery
                .OrderBy(q => q.QuestionId) // Sắp xếp theo ID để thứ tự cố định
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Lưu thông tin phân trang vào ViewBag
            ViewBag.SelectedDifficulty = difficulty;
            ViewBag.SelectedCategory = category;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(questions);
        }

        // GET: /Question/Create
        public IActionResult Create()
        {
            var model = new Question
            {
                QuestionOptions = new List<QuestionOption>
                {
                    new QuestionOption(),
                    new QuestionOption(),
                    new QuestionOption(),
                    new QuestionOption()
                }
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Question model)
        {
            if (ModelState.IsValid)
            {
                model.QuestionOptions ??= new List<QuestionOption>();
                foreach (var option in model.QuestionOptions)
                {
                    option.QuestionId = null;
                }

                _context.Questions.Add(model);
                _context.SaveChanges();

                return RedirectToAction("Read", "Question");
            }
            return View(model);
        }

        // GET: /Question/Edit/{id}
        public IActionResult Update(int id)
        {
            var question = _context.Questions
                .Include(q => q.QuestionOptions)
                .FirstOrDefault(q => q.QuestionId == id);

            if (question == null)
            {
                return NotFound();
            }

            return View(question);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(Question model)
        {
            if (ModelState.IsValid)
            {
                var existingQuestion = _context.Questions
                    .Include(q => q.QuestionOptions)
                    .FirstOrDefault(q => q.QuestionId == model.QuestionId);

                if (existingQuestion == null)
                {
                    return NotFound();
                }

                existingQuestion.Content = model.Content;
                existingQuestion.ImagePath = model.ImagePath;
                existingQuestion.Difficulty = model.Difficulty;
                existingQuestion.Category = model.Category;

                _context.QuestionOptions.RemoveRange(existingQuestion.QuestionOptions);
                existingQuestion.QuestionOptions = model.QuestionOptions;

                _context.SaveChanges();
                return RedirectToAction("Read", "Question");
            }
            return View(model);
        }

        public IActionResult Delete(int id)
        {
            var question = _context.Questions
                .Include(q => q.QuestionOptions)
                .FirstOrDefault(q => q.QuestionId == id);

            if (question == null)
            {
                return NotFound();
            }

            // Xóa các bản ghi liên quan trong TestQuestions
            var testQuestions = _context.TestQuestions.Where(tq => tq.QuestionId == id).ToList();
            if (testQuestions.Any())
            {
                _context.TestQuestions.RemoveRange(testQuestions);
            }

            // Xóa Question và các QuestionOptions
            _context.Questions.Remove(question);
            _context.SaveChanges();

            return RedirectToAction("Read");
        }

        public IActionResult Create_V2()
        {
            var model = new Question
            {
                QuestionOptions = new List<QuestionOption>
        {
            new QuestionOption(),
            new QuestionOption(),
            new QuestionOption(),
            new QuestionOption()
        }
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create_V2(Question model)
        {
            if (ModelState.IsValid)
            {
                // Đảm bảo QuestionOptions không null
                model.QuestionOptions ??= new List<QuestionOption>();

                // Kiểm tra và loại bỏ các đáp án rỗng (nếu có)
                model.QuestionOptions = model.QuestionOptions
                    .Where(opt => !string.IsNullOrWhiteSpace(opt.OptionText))
                    .ToList();

                // Đảm bảo có ít nhất một đáp án đúng
                if (!model.QuestionOptions.Any(opt => opt.IsCorrect))
                {
                    ModelState.AddModelError("", "Phải có ít nhất một đáp án đúng.");
                    return View(model);
                }

                // Gán QuestionId cho các QuestionOptions (sẽ được tự động gán sau khi lưu)
                foreach (var option in model.QuestionOptions)
                {
                    option.QuestionId = null;
                }

                _context.Questions.Add(model);
                _context.SaveChanges();

                return RedirectToAction("Create_V2", "Question");
            }

            // Nếu ModelState không hợp lệ, đảm bảo QuestionOptions đủ 4 phần tử để hiển thị lại form
            if (model.QuestionOptions == null || model.QuestionOptions.Count < 4)
            {
                model.QuestionOptions = new List<QuestionOption>
        {
            new QuestionOption(),
            new QuestionOption(),
            new QuestionOption(),
            new QuestionOption()
        };
            }

            return View(model);
        }
    }
}