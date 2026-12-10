using System.Text.Json.Serialization;
namespace InnovationHubApi.Dtos;
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record InitiativeInput(string? Title, string? Type, string? Summary, string? Description, string? Problem, string? Beneficiaries, string? Category, string[]? SkillIds, int Capacity, string? Visibility, string[]? Tags);
public record PersonDto(string Id, string FullName);
public record MemberDto(PersonDto User, string Role, DateTime JoinedAt);
public record InitiativeRestrictedDto(string Id, string Title, string Type, string Summary, string Category, IReadOnlyList<SkillDto> Skills);
public record InitiativeSummaryDto(string Id, string Title, string Type, string Summary, string Category, IReadOnlyList<SkillDto> Skills, string Visibility, string Status, int Capacity, int MemberCount, DateTime CreatedAt);
public record InitiativeDetailDto(string Id, string Title, string Type, string Summary, string Category, IReadOnlyList<SkillDto> Skills, string Description, string? Problem, string? Beneficiaries, int Capacity, string Visibility, string Status, PersonDto Owner, IReadOnlyList<MemberDto> Members, IReadOnlyList<string> Tags, DateTime? PublishedAt, DateTime CreatedAt, DateTime UpdatedAt);
public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int Size, int Total, int TotalPages);
