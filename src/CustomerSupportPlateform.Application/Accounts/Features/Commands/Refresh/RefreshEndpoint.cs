using CustomerSupportPlateform.Application.Accounts.Features.Dtos;
using CustomerSupportPlateform.Domain.Exceptions;

namespace CustomerSupportPlateform.Application.Accounts.Features.Commands.Refresh;

public record RefreshRequest(string RefreshToken);

public record RefreshCommand(string RefreshToken) : IRequest<AuthResponseDto>;

public class RefreshCommandValidator : AbstractValidator<RefreshCommand>
{
    public RefreshCommandValidator()
    {
        RuleFor(c => c.RefreshToken).NotEmpty();
    }
}

public class RefreshHandler(IAuthTokenService tokens) : IRequestHandler<RefreshCommand, AuthResponseDto>
{
    public async ValueTask<AuthResponseDto> Handle(RefreshCommand request, CancellationToken cancellationToken)
    {
        var refreshed = await tokens.RefreshAsync(request.RefreshToken, cancellationToken)
            ?? throw new InvalidCredentialsException("Refresh token is invalid or expired.");

        return new AuthResponseDto(
            refreshed.Tokens.AccessToken,
            refreshed.Tokens.RefreshToken,
            refreshed.Tokens.AccessTokenExpiresAt,
            refreshed.User.Email ?? string.Empty,
            refreshed.User.FirstName,
            refreshed.User.LastName,
            refreshed.Roles);
    }
}

public class RefreshEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/refresh", async (IMediator sender, RefreshRequest request,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RefreshCommand(request.RefreshToken), cancellationToken);
            return Results.Ok(result);
        })
        .WithTags("Auth")
        .AllowAnonymous();
    }
}
