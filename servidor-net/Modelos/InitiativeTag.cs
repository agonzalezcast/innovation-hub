using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class InitiativeTag
{
    public int InitiativeId { get; set; }

    public int Position { get; set; }

    public string Value { get; set; } = null!;

    public virtual Initiative Initiative { get; set; } = null!;
}
