using CustomerSupportPlateform.Domain.Entities;

namespace CustomerSupportPlateform.Tests;

public class RefreshTokenTests
{
    [Fact]
    public void CreateNew_IsActiveUntilRevoked()
    {
        var token = RefreshToken.CreateNew("user-1", "hash", DateTime.UtcNow.AddDays(14));

        Assert.True(token.IsActive);

        token.Revoke();

        Assert.False(token.IsActive);
        Assert.NotNull(token.RevokedAt);
    }

    [Fact]
    public void ExpiredToken_IsNotActive()
    {
        var token = RefreshToken.CreateNew("user-1", "hash", DateTime.UtcNow.AddMinutes(-1));

        Assert.False(token.IsActive);
    }
}
