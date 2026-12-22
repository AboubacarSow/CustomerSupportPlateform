using CustomerSupportPlateform.Application.Admin.Features.Dtos;
using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Application.Admin.Features.Queries.GetSessionMessages;

public record GetAdminSessionMessagesQuery(Guid SessionId) : IRequest<IReadOnlyList<AdminMessageDto>>;

public class GetAdminSessionMessagesHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetAdminSessionMessagesQuery, IReadOnlyList<AdminMessageDto>>
{
    public async ValueTask<IReadOnlyList<AdminMessageDto>> Handle(GetAdminSessionMessagesQuery request,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.Sessions.AnyAsync(s => s.Id == request.SessionId, cancellationToken);
        if (!exists)
            throw new NotFoundException($"Chat session {request.SessionId} was not found.");

        return await dbContext.ConversationMessages
            .Where(m => m.SessionId == request.SessionId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new AdminMessageDto(m.Id, m.Role, m.Content, m.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}

public class GetAdminSessionMessagesEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/sessions/{id:Guid}/messages",
            async (IMediator sender, Guid id, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetAdminSessionMessagesQuery(id), cancellationToken);
            return Results.Ok(result);
        })
        .WithDescription("Returns the transcript of any session")
        .WithTags("Admin")
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}
