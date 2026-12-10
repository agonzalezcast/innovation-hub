namespace InnovationHubApi.Dtos;
public record RegisterDto(string? FirstName, string? LastName, string? SecondLastName, string? Email, string? Password, string? PasswordConfirmation, string? MemberType, string? Career, bool AcceptTerms);
public record LoginDto(string? Email, string? Password);
public record UserSelfDto(string Id, string FullName, string MemberType, string Career, string Description, IReadOnlyList<SkillDto> Skills, IReadOnlyList<string> Interests, string Availability, string? PortfolioUrl, string FirstName, string LastName, string SecondLastName, string Email, bool Active, DateTime CreatedAt, DateTime UpdatedAt);
public record LoginResponse(string Token, UserSelfDto User);
