using CustomerSupportPlateform.Application.Admin.Features.Dtos;
using CustomerSupportPlateform.Application.KnowledgeDocuments.Features.Queries.ListDocuments;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Application.Admin.Features.Queries.ListSessions;

public record ListSessionsQuery(int Page, int PageSize, string? Search)
    : IRequest<PagedResult<AdminSessionDto>>;

public class ListSessionsValidator : AbstractValidator<ListSessionsQuery>
{
    public ListSessionsValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}

public class ListSessionsHandler(IApplicationDbContext dbContext)
    : IRequestHandler<ListSessionsQuery, PagedResult<AdminSessionDto>>
{
    public async ValueTask<PagedResult<AdminSessionDto>> Handle(ListSessionsQuery request,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Sessions.AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(s =>
                (s.Title != null && s.Title.Contains(term))
                || (s.ClientId != null && s.ClientId.Contains(term))
                || (s.UserId != null && s.UserId.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(s => s.LastUpdatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(s => new AdminSessionDto(s.Id, s.Title, s.UserId, s.ClientId, s.MessageCount,
                s.CreatedAt, s.LastUpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminSessionDto>(items, request.Page, request.PageSize, total);
    }
}

public class ListSessionsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/sessions", async (IMediator sender, int? page, int? pageSize, string? search,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListSessionsQuery(page ?? 1, pageSize ?? 20, search),
                cancellationToken);

            return Results.Ok(result);
        })
        .WithDescription("Lists chat sessions, paginated")
        .WithTags("Admin")
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}
