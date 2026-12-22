using CustomerSupportPlateform.Application.Chats.ActionFilters;
using System.Security.Claims;

namespace CustomerSupportPlateform.Application.Chats.Features.Commands.ChatCompletion;


public record ChatCompletionRequest(Guid SessionId, string Question, string? ClientId = null);
public record ChatCompletionResponse(string Message);

public class ChatCompletionEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/chat", async (IMediator sender, ChatCompletionRequest request,
            ClaimsPrincipal user, CancellationToken cancellationToken) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var clientId = request.ClientId;

            var result = await sender.Send(
                new ChatCompletionCommand(request.SessionId, request.Question, userId, clientId),
                cancellationToken);

            return Results.Ok(new ChatCompletionResponse(result.Message));
        })
        .WithTags("Chats")
        .AllowAnonymous()
        .AddEndpointFilter<ChatEndpointFilter>()
        .RequireRateLimiting("chat");
    }
}
