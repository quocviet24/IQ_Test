using System;
using System.Collections.Generic;

namespace IQTestProject.Models;

public partial class Account
{
    public int AccountId { get; set; }

    public int? UserId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime? LastLogin { get; set; }

    public virtual User? User { get; set; }
}
