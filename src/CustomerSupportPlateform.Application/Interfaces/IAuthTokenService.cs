namespace CustomerSupportPlateform.Application.Interfaces;

public interface IAuthTokenService
{
    Task<AuthTokenResult> IssueTokensAsync(ApplicationUser user, IReadOnlyList<string> roles,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a refresh token, rotates it (revokes the old one, issues a new pair) and
    /// returns the new tokens together with the user they belong to.
    /// </summary>
    Task<RefreshResult?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default);
}

public record AuthTokenResult(string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAt,
    DateTimeOffset RefreshTokenExpiresAt);

public record RefreshResult(AuthTokenResult Tokens, ApplicationUser User, IReadOnlyList<string> Roles);
