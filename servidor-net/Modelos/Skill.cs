using System;
using System.Collections.Generic;

namespace InnovationHubApi.Modelos;

public partial class Skill
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Request> Requests { get; set; } = new List<Request>();

    public virtual ICollection<Initiative> Initiatives { get; set; } = new List<Initiative>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
