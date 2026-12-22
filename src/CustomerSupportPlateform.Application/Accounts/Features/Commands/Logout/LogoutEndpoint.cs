namespace CustomerSupportPlateform.Application.Accounts.Features.Commands.Logout;

public record LogoutRequest(string RefreshToken);

public record LogoutCommand(string RefreshToken) : IRequest<Unit>;

public class LogoutHandler(IAuthTokenService tokens) : IRequestHandler<LogoutCommand, Unit>
{
    public async ValueTask<Unit> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        await tokens.RevokeAsync(request.RefreshToken, cancellationToken);
        return Unit.Value;
    }
}

public class LogoutEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/logout", async (IMediator sender, LogoutRequest request,
            CancellationToken cancellationToken) =>
        {
            await sender.Send(new LogoutCommand(request.RefreshToken), cancellationToken);
            return Results.NoContent();
        })
        .WithTags("Auth")
        .RequireAuthorization();
    }
}
