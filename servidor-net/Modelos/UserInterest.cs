using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class UserInterest
{
    public int UserId { get; set; }

    public int Position { get; set; }

    public string Value { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
