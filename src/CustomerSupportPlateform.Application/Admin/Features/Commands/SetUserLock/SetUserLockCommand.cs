using CustomerSupportPlateform.Application.Admin.Features.Dtos;
using CustomerSupportPlateform.Domain.Exceptions;

namespace CustomerSupportPlateform.Application.Admin.Features.Commands.SetUserLock;

public record SetUserLockCommand(string UserId, bool LockedOut, string ActingUserId) : IRequest<AdminUserDto>;

public class SetUserLockHandler(IUserAuthService users)
    : IRequestHandler<SetUserLockCommand, AdminUserDto>
{
    public async ValueTask<AdminUserDto> Handle(SetUserLockCommand request, CancellationToken cancellationToken)
    {
        if (string.Equals(request.UserId, request.ActingUserId, StringComparison.Ordinal))
            throw new InvalidOperationException("You cannot lock your own account.");

        var user = await users.FindByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        await users.SetLockedOutAsync(user, request.LockedOut, cancellationToken);

        var updated = await users.GetUserWithRolesAsync(user.Id, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        return new AdminUserDto(updated.User.Id, updated.User.Email ?? string.Empty, updated.User.FirstName,
            updated.User.LastName, updated.Roles, request.LockedOut, updated.User.CreatedAt);
    }
}

public class SetUserLockEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/admin/users/{id}/lock",
            async (IMediator sender, string id, SetUserLockRequest request,
                System.Security.Claims.ClaimsPrincipal principal, CancellationToken cancellationToken) =>
        {
            var actingUserId = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? throw new NotFoundException("User not found.");

            var result = await sender.Send(
                new SetUserLockCommand(id, request.LockedOut, actingUserId), cancellationToken);

            return Results.Ok(result);
        })
        .WithDescription("Locks or unlocks an account")
        .WithTags("Admin")
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}

public record SetUserLockRequest(bool LockedOut);
