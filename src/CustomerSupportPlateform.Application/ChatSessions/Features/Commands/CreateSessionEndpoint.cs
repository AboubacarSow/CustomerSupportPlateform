using System.Security.Claims;

namespace CustomerSupportPlateform.Application.ChatSessions.Features.Commands;

public record CreateSessionRequest(string? ClientId);

public class CreateSessionEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/sessions", async (IMediator sender, CreateSessionRequest? request,
            ClaimsPrincipal user, CancellationToken cancellationToken) =>
        {
            // The server always generates the session id; the client only supplies an optional
            // anonymous client id (widget or mobile installation).
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var newSession = await sender.Send(new CreateSessionCommand(userId, request?.ClientId),
                cancellationToken);

            return Results.Ok(newSession);
        })
        .WithDisplayName("Create a session to start chatting")
        .WithTags("Sessions")
        .AllowAnonymous();
    }
}
