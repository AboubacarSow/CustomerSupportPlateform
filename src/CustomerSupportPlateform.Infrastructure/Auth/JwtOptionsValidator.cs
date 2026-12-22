using Microsoft.Extensions.Options;

namespace CustomerSupportPlateform.Infrastructure.Auth;

/// <summary>Validates the JWT configuration at startup so the API never runs with a weak key.</summary>
public class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.SigningKey))
            failures.Add("Jwt:SigningKey is required. Configure it with dotnet user-secrets or an environment variable.");
        else if (options.SigningKey.Length < 32)
            failures.Add("Jwt:SigningKey must be at least 32 characters long.");

        if (string.IsNullOrWhiteSpace(options.Issuer))
            failures.Add("Jwt:Issuer is required.");

        if (string.IsNullOrWhiteSpace(options.Audience))
            failures.Add("Jwt:Audience is required.");

        if (options.AccessTokenMinutes <= 0)
            failures.Add("Jwt:AccessTokenMinutes must be greater than zero.");

        if (options.RefreshTokenDays <= 0)
            failures.Add("Jwt:RefreshTokenDays must be greater than zero.");

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
