using CustomerSupportPlateform.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace CustomerSupportPlateform.Infrastructure.Auth;

internal class JwtTokenService(IOptions<JwtOptions> options, ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : IAuthTokenService
{
    private readonly JwtOptions _options = options.Value;

    public async Task<AuthTokenResult> IssueTokensAsync(ApplicationUser user, IReadOnlyList<string> roles,
        CancellationToken cancellationToken = default)
    {
        var accessExpires = DateTimeOffset.UtcNow.AddMinutes(_options.AccessTokenMinutes);
        var accessToken = CreateAccessToken(user, roles, accessExpires);

        var refreshToken = GenerateRefreshToken();
        var refreshExpires = DateTimeOffset.UtcNow.AddDays(_options.RefreshTokenDays);

        dbContext.Add(RefreshToken.CreateNew(user.Id, Hash(refreshToken), refreshExpires.UtcDateTime));
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthTokenResult(accessToken, refreshToken, accessExpires, refreshExpires);
    }

    public async Task<RefreshResult?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = Hash(refreshToken);

        var stored = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null || !stored.IsActive)
            return null;

        var user = await userManager.FindByIdAsync(stored.UserId);
        if (user is null)
            return null;

        var roles = (await userManager.GetRolesAsync(user)).ToList();

        // Rotate: the presented token is revoked before a new pair is issued.
        stored.Revoke();
        await dbContext.SaveChangesAsync(cancellationToken);

        var tokens = await IssueTokensAsync(user, roles, cancellationToken);

        return new RefreshResult(tokens, user, roles);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = Hash(refreshToken);
        var stored = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null || stored.RevokedAt is not null)
            return;

        stored.Revoke();
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private string CreateAccessToken(ApplicationUser user, IReadOnlyList<string> roles, DateTimeOffset expires)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires.UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    private static string Hash(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
