using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class Initiative
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string TitleKey { get; set; } = null!;

    public string Type { get; set; } = null!;

    public string Summary { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string? Problem { get; set; }

    public string? Beneficiaries { get; set; }

    public string Category { get; set; } = null!;

    public int Capacity { get; set; }

    public string Visibility { get; set; } = null!;

    public string Status { get; set; } = null!;

    public int OwnerId { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<InitiativeMember> InitiativeMembers { get; set; } = new List<InitiativeMember>();

    public virtual ICollection<InitiativeTag> InitiativeTags { get; set; } = new List<InitiativeTag>();

    public virtual User Owner { get; set; } = null!;

    public virtual Project? Project { get; set; }

    public virtual ICollection<Request> Requests { get; set; } = new List<Request>();

    public virtual ICollection<Skill> Skills { get; set; } = new List<Skill>();
}
