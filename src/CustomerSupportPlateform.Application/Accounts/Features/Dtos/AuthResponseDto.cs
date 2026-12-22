namespace CustomerSupportPlateform.Application.Accounts.Features.Dtos;

public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    string Email,
    string FirstName,
    string LastName,
    IReadOnlyList<string> Roles);

public record MeDto(string Id, string Email, string FirstName, string LastName, IReadOnlyList<string> Roles);
