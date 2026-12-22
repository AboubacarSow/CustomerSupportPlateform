using CustomerSupportPlateform.Application.Accounts.Features.Dtos;
using CustomerSupportPlateform.Domain.Exceptions;

namespace CustomerSupportPlateform.Application.Accounts.Features.Commands.Register;

public record RegisterRequest(string Email, string Password, string FirstName, string LastName);

public record RegisterCommand(string Email, string Password, string FirstName, string LastName)
    : IRequest<AuthResponseDto>;

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(c => c.Email).NotEmpty().EmailAddress();
        RuleFor(c => c.Password).NotEmpty().MinimumLength(8);
        RuleFor(c => c.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.LastName).NotEmpty().MaximumLength(100);
    }
}

public class RegisterHandler(IUserAuthService users, IAuthTokenService tokens)
    : IRequestHandler<RegisterCommand, AuthResponseDto>
{
    public async ValueTask<AuthResponseDto> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var user = await users.RegisterAsync(request.Email, request.Password, request.FirstName,
            request.LastName, cancellationToken);

        var roles = await users.GetRolesAsync(user, cancellationToken);
        var token = await tokens.IssueTokensAsync(user, roles, cancellationToken);

        return new AuthResponseDto(token.AccessToken, token.RefreshToken,
            token.AccessTokenExpiresAt, user.Email!, user.FirstName, user.LastName, roles);
    }
}

public class RegisterEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/register", async (IMediator sender, RegisterRequest request,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RegisterCommand(request.Email, request.Password, request.FirstName, request.LastName),
                cancellationToken);

            return Results.Ok(result);
        })
        .WithTags("Auth")
        .AllowAnonymous();
    }
}
