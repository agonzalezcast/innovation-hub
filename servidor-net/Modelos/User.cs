using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class User
{
    public int Id { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string SecondLastName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string MemberType { get; set; } = null!;

    public string Career { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Availability { get; set; } = null!;

    public string? PortfolioUrl { get; set; }

    public bool Active { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<InitiativeMember> InitiativeMembers { get; set; } = new List<InitiativeMember>();

    public virtual ICollection<Initiative> Initiatives { get; set; } = new List<Initiative>();

    public virtual ICollection<Request> Requests { get; set; } = new List<Request>();

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();

    public virtual ICollection<UserInterest> UserInterests { get; set; } = new List<UserInterest>();

    public virtual ICollection<Skill> Skills { get; set; } = new List<Skill>();
}
