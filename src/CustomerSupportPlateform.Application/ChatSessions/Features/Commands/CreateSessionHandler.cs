using CustomerSupportPlateform.Application.ChatSessions.Features.Dtos;

namespace CustomerSupportPlateform.Application.ChatSessions.Features.Commands;

public record CreateSessionCommand(string? UserId, string? ClientId) : IRequest<SessionDto>;

public class CreateSessionHandler(IApplicationDbContext dbContext)
    : IRequestHandler<CreateSessionCommand, SessionDto>
{
    public async ValueTask<SessionDto> Handle(CreateSessionCommand command, CancellationToken cancellationToken)
    {
        var session = Session.CreateNew(command.UserId, command.ClientId);

        dbContext.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new SessionDto(session.Id, session.CreatedAt);
    }
}
