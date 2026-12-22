using CustomerSupportPlateform.Application.Admin.Features.Dtos;

namespace CustomerSupportPlateform.Application.Admin.Features.Queries.ListUsers;

public record ListUsersQuery(string? Search) : IRequest<IReadOnlyList<AdminUserDto>>;

public class ListUsersHandler(IUserAuthService users)
    : IRequestHandler<ListUsersQuery, IReadOnlyList<AdminUserDto>>
{
    public async ValueTask<IReadOnlyList<AdminUserDto>> Handle(ListUsersQuery request,
        CancellationToken cancellationToken)
    {
        var all = await users.ListUsersAsync(cancellationToken);

        var query = all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(u =>
                (u.User.Email ?? string.Empty).Contains(term, StringComparison.OrdinalIgnoreCase)
                || u.User.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || u.User.LastName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .Select(u => new AdminUserDto(u.User.Id, u.User.Email ?? string.Empty, u.User.FirstName,
                u.User.LastName, u.Roles, u.User.LockoutEnd is not null && u.User.LockoutEnd > DateTimeOffset.UtcNow,
                u.User.CreatedAt))
            .ToList();
    }
}

public class ListUsersEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/users", async (IMediator sender, string? search,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListUsersQuery(search), cancellationToken);
            return Results.Ok(result);
        })
        .WithDescription("Lists accounts with their roles")
        .WithTags("Admin")
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}
