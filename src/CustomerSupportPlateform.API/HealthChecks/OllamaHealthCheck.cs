using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CustomerSupportPlateform.API.HealthChecks;

/// <summary>Reports healthy when the configured Ollama endpoint answers its version probe.</summary>
public class OllamaHealthCheck(IHttpClientFactory httpClientFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var client = httpClientFactory.CreateClient("Ollama-Health");
            var response = await client.GetAsync("api/version", cancellationToken);

            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy("Ollama is reachable.")
                : HealthCheckResult.Degraded($"Ollama returned {(int)response.StatusCode}.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Ollama is not reachable.", ex);
        }
    }
}
