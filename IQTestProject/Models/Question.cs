using System;
using System.Collections.Generic;

namespace IQTestProject.Models;

public partial class Question
{
    public int QuestionId { get; set; }

    public string Content { get; set; } = null!;

    public string? ImagePath { get; set; }

    public string Difficulty { get; set; } = null!;

    public int? CreatedBy { get; set; }

    public string Category { get; set; } = null!;

    public virtual User? CreatedByNavigation { get; set; }
    public List<QuestionOption> QuestionOptions { get; set; } = new List<QuestionOption>();

    public virtual ICollection<TestQuestion> TestQuestions { get; set; } = new List<TestQuestion>();
}
