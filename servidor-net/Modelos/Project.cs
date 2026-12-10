using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class Project
{
    public int Id { get; set; }

    public int InitiativeId { get; set; }

    public string Name { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Objective { get; set; } = null!;

    public DateOnly StartDate { get; set; }

    public DateOnly? EstimatedEndDate { get; set; }

    public string Status { get; set; } = null!;

    public string? RepositoryUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Initiative Initiative { get; set; } = null!;

    public virtual ICollection<ProjectTechnology> ProjectTechnologies { get; set; } = new List<ProjectTechnology>();
}
