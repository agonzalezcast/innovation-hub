using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class InitiativeMember
{
    public int InitiativeId { get; set; }

    public int UserId { get; set; }

    public string Role { get; set; } = null!;

    public DateTime JoinedAt { get; set; }

    public int Position { get; set; }

    public virtual Initiative Initiative { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
