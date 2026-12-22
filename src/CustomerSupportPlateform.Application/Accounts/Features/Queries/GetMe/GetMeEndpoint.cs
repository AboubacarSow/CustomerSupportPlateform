using System.Security.Claims;
using CustomerSupportPlateform.Application.Accounts.Features.Dtos;
using CustomerSupportPlateform.Domain.Exceptions;

namespace CustomerSupportPlateform.Application.Accounts.Features.Queries.GetMe;

public record GetMeQuery(string UserId) : IRequest<MeDto>;

public class GetMeHandler(IUserAuthService users) : IRequestHandler<GetMeQuery, MeDto>
{
    public async ValueTask<MeDto> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(request.UserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var roles = await users.GetRolesAsync(user, cancellationToken);

        return new MeDto(user.Id, user.Email ?? string.Empty, user.FirstName, user.LastName, roles);
    }
}

public class GetMeEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/account/me", async (IMediator sender, ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new NotFoundException("User not found.");

            var result = await sender.Send(new GetMeQuery(userId), cancellationToken);
            return Results.Ok(result);
        })
        .WithTags("Auth")
        .RequireAuthorization();
    }
}
