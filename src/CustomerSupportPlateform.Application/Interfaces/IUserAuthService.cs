namespace CustomerSupportPlateform.Application.Interfaces;

/// <summary>Identity operations used by the auth and admin endpoints.</summary>
public interface IUserAuthService
{
    Task<ApplicationUser> RegisterAsync(string email, string password, string firstName, string lastName,
        CancellationToken cancellationToken = default);

    Task<ApplicationUser?> ValidateCredentialsAsync(string email, string password,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetRolesAsync(ApplicationUser user, CancellationToken cancellationToken = default);

    Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Returns every account with its roles, newest first.</summary>
    Task<IReadOnlyList<UserWithRoles>> ListUsersAsync(CancellationToken cancellationToken = default);

    Task<UserWithRoles?> GetUserWithRolesAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Replaces the roles of an account with the given set.</summary>
    Task SetRolesAsync(ApplicationUser user, IEnumerable<string> roles,
        CancellationToken cancellationToken = default);

    /// <summary>Locks or unlocks an account (a locked account can no longer sign in).</summary>
    Task SetLockedOutAsync(ApplicationUser user, bool lockedOut, CancellationToken cancellationToken = default);
}

public record UserWithRoles(ApplicationUser User, IReadOnlyList<string> Roles);
