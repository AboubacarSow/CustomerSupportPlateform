using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace CustomerSupportPlateform.Infrastructure.Auth;

/// <summary>Creates the required roles and configured administrator account on startup.</summary>
public class RoleSeeder(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    IConfiguration configuration,
    ILogger<RoleSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var role in new[] { Roles.Admin, Roles.User })
        {
            if (await roleManager.RoleExistsAsync(role))
                continue;

            var result = await roleManager.CreateAsync(
                new ApplicationRole { Name = role, NormalizedName = role.ToUpperInvariant() });
            EnsureSucceeded(result, $"create role '{role}'");
            logger.LogInformation("Seeded role {Role}", role);
        }

        var adminSeed = configuration.GetRequiredSection("AdminSeed");
        var email = adminSeed["Email"];
        var password = adminSeed["Password"];
        var firstName = adminSeed["FirstName"];
        var lastName = adminSeed["LastName"];

        if (string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(password)
            || string.IsNullOrWhiteSpace(firstName)
            || string.IsNullOrWhiteSpace(lastName))
        {
            throw new InvalidOperationException(
                "AdminSeed:Email, Password, FirstName, and LastName must all be configured.");
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };

            var createResult = await userManager.CreateAsync(admin, password);
            EnsureSucceeded(createResult, $"create admin user '{email}'");
            logger.LogInformation("Seeded admin user {Email}", email);
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, Roles.Admin);
            EnsureSucceeded(roleResult, $"assign the Admin role to '{email}'");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not {operation}: {string.Join(" ", result.Errors.Select(error => error.Description))}");
        }
    }
}
