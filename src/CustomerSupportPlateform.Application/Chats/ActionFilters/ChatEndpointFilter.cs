using System.Security.Cryptography;
using System.Text;

namespace CustomerSupportPlateform.Application.Chats.ActionFilters;

/// <summary>
/// Protects the public /api/chat endpoint with a shared API key sent in the X-API-KEY header.
/// The key is read from configuration (Chat:ApiKey) — never hard-coded — and compared in
/// fixed time. An empty configured key disables the check (development only).
/// </summary>
public class ChatEndpointFilter(IConfiguration configuration, ILogger<ChatEndpointFilter> logger)
    : IEndpointFilter
{
    public const string HeaderName = "X-API-KEY";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var expectedKey = configuration["Chat:ApiKey"];
        var httpContext = context.HttpContext;

        // Authenticated users (back-office, mobile app) are identified by their JWT and do
        // not need a widget API key.
        if (httpContext.User?.Identity?.IsAuthenticated == true)
            return await next(context);

        if (string.IsNullOrEmpty(expectedKey))
        {
            logger.LogWarning("Chat:ApiKey is not configured; the X-API-KEY check is disabled.");
            return await next(context);
        }

        var providedKey = httpContext.Request.Headers[HeaderName].ToString();

        if (string.IsNullOrEmpty(providedKey) || !FixedTimeEquals(expectedKey, providedKey))
        {
            logger.LogWarning("Rejected /api/chat request with missing or invalid API key");
            return Results.Problem(
                title: "Unauthorized",
                detail: "A valid X-API-KEY header is required.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return await next(context);
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var aBytes = Encoding.UTF8.GetBytes(a);
        var bBytes = Encoding.UTF8.GetBytes(b);
        return aBytes.Length == bBytes.Length && CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
    }
}
