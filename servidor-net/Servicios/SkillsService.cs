using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Servicios;
public class SkillsService(InnovationHubContext context)
{
    public async Task<SkillsResponse> ListarAsync(string? q, CancellationToken cancellationToken)
    {
        var query = context.Skills.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(skill => skill.Name.Contains(q.Trim()));
        var skills = await query.OrderBy(skill => skill.Name)
            .Select(skill => new SkillDto(skill.Id.ToString(), skill.Name))
            .ToListAsync(cancellationToken);
        return new SkillsResponse(skills);
    }
}
