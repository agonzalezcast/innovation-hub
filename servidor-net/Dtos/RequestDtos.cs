using System.Text.Json.Serialization;
namespace InnovationHubApi.Dtos;
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record RequestCreateDto(string? InitiativeId, string? MainSkillId, string? Message, string? Role, string? Availability);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record RequestUpdateDto(string? MainSkillId, string? Message, string? Role, string? Availability);
public record InitiativeReferenceDto(string Id, string Title);
public record ParticipationRequestDto(string Id, InitiativeReferenceDto Initiative, PersonDto Requester, string Message, SkillDto MainSkill, string Role, string Availability, string Status, DateTime CreatedAt, DateTime UpdatedAt, DateTime? ResolvedAt);
