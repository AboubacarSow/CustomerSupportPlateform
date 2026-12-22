using CustomerSupportPlateform.Application.KnowledgeDocuments.Features.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Application.KnowledgeDocuments.Features.Queries.ListDocuments;

public record ListDocumentsQuery(int Page, int PageSize, Language? Language, IndexStatus? Status)
    : IRequest<PagedResult<DocumentDto>>;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public class ListDocumentsValidator : AbstractValidator<ListDocumentsQuery>
{
    public ListDocumentsValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}

public class ListDocumentsHandler(IApplicationDbContext dbContext)
    : IRequestHandler<ListDocumentsQuery, PagedResult<DocumentDto>>
{
    public async ValueTask<PagedResult<DocumentDto>> Handle(ListDocumentsQuery request,
        CancellationToken cancellationToken)
    {
        var query = dbContext.KnowledgeDocuments.AsQueryable();

        if (request.Language is not null)
            query = query.Where(d => d.Language == request.Language);

        if (request.Status is not null)
            query = query.Where(d => d.Status == request.Status);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(d => d.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<DocumentDto>(
            items.Select(DocumentMapper.ToDto).ToList(),
            request.Page, request.PageSize, total);
    }
}

public class ListDocumentsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/knowledges", async (IMediator sender, int? page, int? pageSize,
            Language? language, IndexStatus? status, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListDocumentsQuery(
                page ?? 1,
                pageSize ?? 20,
                language,
                status), cancellationToken);

            return Results.Ok(result);
        })
        .WithDescription("Lists knowledge documents, paginated")
        .WithTags("Knowledges")
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}
