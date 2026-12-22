using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Application.ChatSessions.Features.Queries.GetMessages;


public record MessageDto(Guid Id, string Role, string Content, DateTime CreatedAt);

public record GetMessagesQuery(Guid SessionId, int Limit, string? UserId, string? ClientId)
    : IRequest<IReadOnlyList<MessageDto>>;

public class GetMessagesValidator : AbstractValidator<GetMessagesQuery>
{
    public GetMessagesValidator()
    {
        RuleFor(q => q.Limit).InclusiveBetween(1, 200);
    }
}

public class GetMessagesHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetMessagesQuery, IReadOnlyList<MessageDto>>
{
    public async ValueTask<IReadOnlyList<MessageDto>> Handle(GetMessagesQuery request,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.Sessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SessionId, cancellationToken)
            ?? throw new NotFoundException($"Chat session {request.SessionId} was not found.");

        var isOwner = session.UserId is not null && session.UserId == request.UserId;
        var isAnonymousOwner = session.UserId is null
                               && !string.IsNullOrEmpty(session.ClientId)
                               && session.ClientId == request.ClientId;

        if (!isOwner && !isAnonymousOwner)
            throw new NotFoundException($"Chat session {request.SessionId} was not found.");

        var messages = await dbContext.ConversationMessages
            .AsNoTracking()
            .Where(m => m.SessionId == request.SessionId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(request.Limit)
            .ToListAsync(cancellationToken);

        messages.Reverse();

        return [.. messages.Select(m => new MessageDto(m.Id, m.Role, m.Content, m.CreatedAt))];
    }
}
