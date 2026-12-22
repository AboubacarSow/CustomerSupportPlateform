using CustomerSupportPlateform.Application.Accounts.Features.Dtos;
using CustomerSupportPlateform.Domain.Exceptions;

namespace CustomerSupportPlateform.Application.Accounts.Features.Commands.Login;

public record LoginRequest(string Email, string Password);

public record LoginCommand(string Email, string Password) : IRequest<AuthResponseDto>;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(c => c.Email).NotEmpty().EmailAddress();
        RuleFor(c => c.Password).NotEmpty();
    }
}

public class LoginHandler(IUserAuthService users, IAuthTokenService tokens)
    : IRequestHandler<LoginCommand, AuthResponseDto>
{
    public async ValueTask<AuthResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await users.ValidateCredentialsAsync(request.Email, request.Password, cancellationToken)
            ?? throw new InvalidCredentialsException("Invalid email or password.");

        var roles = await users.GetRolesAsync(user, cancellationToken);
        var token = await tokens.IssueTokensAsync(user, roles, cancellationToken);

        return new AuthResponseDto(token.AccessToken, token.RefreshToken,
            token.AccessTokenExpiresAt, user.Email!, user.FirstName, user.LastName, roles);
    }
}

public class LoginEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (IMediator sender, LoginRequest request,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken);
            return Results.Ok(result);
        })
        .WithTags("Auth")
        .AllowAnonymous();
    }
}
