using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class ProjectTechnology
{
    public int ProjectId { get; set; }

    public int Position { get; set; }

    public string Value { get; set; } = null!;

    public virtual Project Project { get; set; } = null!;
}
