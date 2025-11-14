using System;
using System.Collections.Generic;

namespace IQTestProject.Models;

public partial class Test
{
    public int TestId { get; set; }

    public int? UserId { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public int? Score { get; set; }

    public bool? Completed { get; set; }

    public virtual ICollection<TestQuestion> TestQuestions { get; set; } = new List<TestQuestion>();

    public virtual User? User { get; set; }
}
