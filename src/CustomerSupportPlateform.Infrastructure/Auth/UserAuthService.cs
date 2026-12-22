using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Infrastructure.Auth;

internal class UserAuthService(UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager)
    : IUserAuthService
{
    public async Task<ApplicationUser> RegisterAsync(string email, string password, string firstName,
        string lastName, CancellationToken cancellationToken = default)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            throw new InvalidOperationException("An account with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await EnsureRoleAsync(Roles.User);
        await userManager.AddToRoleAsync(user, Roles.User);

        return user;
    }

    public async Task<ApplicationUser?> ValidateCredentialsAsync(string email, string password,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null) return null;

        if (await userManager.IsLockedOutAsync(user)) return null;

        return await userManager.CheckPasswordAsync(user, password) ? user : null;
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(ApplicationUser user,
        CancellationToken cancellationToken = default)
        => (await userManager.GetRolesAsync(user)).ToList();

    public async Task<ApplicationUser?> FindByIdAsync(string userId,
        CancellationToken cancellationToken = default)
        => await userManager.FindByIdAsync(userId);

    public async Task<ApplicationUser?> FindByEmailAsync(string email,
        CancellationToken cancellationToken = default)
        => await userManager.FindByEmailAsync(email);

    public async Task<IReadOnlyList<UserWithRoles>> ListUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await userManager.Users
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync(cancellationToken);

        var result = new List<UserWithRoles>(users.Count);
        foreach (var user in users)
            result.Add(new UserWithRoles(user, await GetRolesAsync(user, cancellationToken)));

        return result;
    }

    public async Task<UserWithRoles?> GetUserWithRolesAsync(string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return null;

        return new UserWithRoles(user, await GetRolesAsync(user, cancellationToken));
    }

    public async Task SetRolesAsync(ApplicationUser user, IEnumerable<string> roles,
        CancellationToken cancellationToken = default)
    {
        var target = roles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        foreach (var role in target)
            await EnsureRoleAsync(role);

        var current = await userManager.GetRolesAsync(user);

        var toRemove = current.Except(target, StringComparer.OrdinalIgnoreCase).ToList();
        if (toRemove.Count > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, toRemove);
            if (!removeResult.Succeeded)
                throw new InvalidOperationException(
                    string.Join(" ", removeResult.Errors.Select(e => e.Description)));
        }

        var toAdd = target.Except(current, StringComparer.OrdinalIgnoreCase).ToList();
        if (toAdd.Count > 0)
        {
            var addResult = await userManager.AddToRolesAsync(user, toAdd);
            if (!addResult.Succeeded)
                throw new InvalidOperationException(
                    string.Join(" ", addResult.Errors.Select(e => e.Description)));
        }
    }

    public async Task SetLockedOutAsync(ApplicationUser user, bool lockedOut,
        CancellationToken cancellationToken = default)
    {
        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, lockedOut ? DateTimeOffset.MaxValue : null);
    }

    private async Task EnsureRoleAsync(string role)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new ApplicationRole { Name = role, NormalizedName = role.ToUpperInvariant() });
    }
}
