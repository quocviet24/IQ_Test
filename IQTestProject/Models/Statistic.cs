using System;
using System.Collections.Generic;

namespace IQTestProject.Models;

public partial class Statistic
{
    public int StatId { get; set; }

    public int? UserId { get; set; }

    public int? TotalTests { get; set; }

    public double? AverageScore { get; set; }

    public int? BestScore { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User? User { get; set; }
}
