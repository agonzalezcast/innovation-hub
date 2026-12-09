using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class Request
{
    public int Id { get; set; }

    public int InitiativeId { get; set; }

    public int RequesterId { get; set; }

    public int MainSkillId { get; set; }

    public string Message { get; set; } = null!;

    public string Role { get; set; } = null!;

    public string Availability { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public virtual Initiative Initiative { get; set; } = null!;

    public virtual Skill MainSkill { get; set; } = null!;

    public virtual User Requester { get; set; } = null!;
}
