using System.Security.Claims;

namespace CustomerSupportPlateform.Application.ChatSessions.Features.Queries.GetMessages;



public class GetMessagesEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/sessions/{id:Guid}/messages", async (IMediator sender, Guid id, int? limit,
            string? clientId, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var result = await sender.Send(
                new GetMessagesQuery(id, limit ?? 50, userId, clientId), cancellationToken);
            return Results.Ok(result);
        })
        .WithTags("Sessions")
        .AllowAnonymous();
    }
}
