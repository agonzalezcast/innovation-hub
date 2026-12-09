namespace InnovationHubApi.Dtos;
public record SkillDto(string Id, string Name);
public record SkillsResponse(IReadOnlyList<SkillDto> Items);
