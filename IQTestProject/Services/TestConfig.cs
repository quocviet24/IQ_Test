namespace IQTestProject.Services
{
    public class TestConfig
    {
        public int TotalQuestions { get; set; } = 30; 
        public int TimeLimit { get; set; } = 1000; 
        public Dictionary<string, double> DifficultyDistribution { get; set; } = new Dictionary<string, double>
        {
            { "Easy", 0.33 },   // 33%
            { "Medium", 0.34 }, // 34%
            { "Hard", 0.33 }    // 33%
        };
        public Dictionary<string, int> CategoryDistribution { get; set; } = new Dictionary<string, int>
        {
            { "Math", 0 }, { "Geography", 0 }, { "Physics", 0 }, { "Literature", 0 }, { "Logic", 30 }, { "Other", 0 }
        }; // 0 nghĩa là không giới hạn, lấy ngẫu nhiên
    }
}