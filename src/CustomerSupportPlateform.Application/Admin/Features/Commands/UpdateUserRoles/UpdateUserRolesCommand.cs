using CustomerSupportPlateform.Application.Admin.Features.Dtos;
using CustomerSupportPlateform.Domain.Exceptions;

namespace CustomerSupportPlateform.Application.Admin.Features.Commands.UpdateUserRoles;

public record UpdateUserRolesCommand(string UserId, IReadOnlyList<string> Roles, string ActingUserId)
    : IRequest<AdminUserDto>;

public class UpdateUserRolesValidator : AbstractValidator<UpdateUserRolesCommand>
{
    public UpdateUserRolesValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();
        RuleFor(c => c.Roles).NotNull();
        RuleForEach(c => c.Roles).NotEmpty();
    }
}

public class UpdateUserRolesHandler(IUserAuthService users)
    : IRequestHandler<UpdateUserRolesCommand, AdminUserDto>
{
    private static readonly string[] KnownRoles = [Roles.Admin, Roles.User];

    public async ValueTask<AdminUserDto> Handle(UpdateUserRolesCommand request,
        CancellationToken cancellationToken)
    {
        if (string.Equals(request.UserId, request.ActingUserId, StringComparison.Ordinal))
            throw new InvalidOperationException("You cannot change your own roles.");

        var user = await users.FindByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var requested = request.Roles
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var unknown = requested.FirstOrDefault(r => !KnownRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
        if (unknown is not null)
            throw new InvalidOperationException($"Unknown role '{unknown}'.");

        if (requested.Count == 0)
            requested.Add(Roles.User);

        await users.SetRolesAsync(user, requested, cancellationToken);

        var updated = await users.GetUserWithRolesAsync(user.Id, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        return new AdminUserDto(updated.User.Id, updated.User.Email ?? string.Empty, updated.User.FirstName,
            updated.User.LastName, updated.Roles, false, updated.User.CreatedAt);
    }
}

public class UpdateUserRolesEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/admin/users/{id}/roles",
            async (IMediator sender, string id, UpdateUserRolesRequest request,
                System.Security.Claims.ClaimsPrincipal principal, CancellationToken cancellationToken) =>
        {
            var actingUserId = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? throw new NotFoundException("User not found.");

            var result = await sender.Send(
                new UpdateUserRolesCommand(id, request.Roles, actingUserId), cancellationToken);

            return Results.Ok(result);
        })
        .WithDescription("Replaces the roles of an account")
        .WithTags("Admin")
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}

public record UpdateUserRolesRequest(IReadOnlyList<string> Roles);
