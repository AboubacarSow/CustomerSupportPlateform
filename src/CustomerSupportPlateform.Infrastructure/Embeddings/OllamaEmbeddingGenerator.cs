using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CustomerSupportPlateform.Infrastructure.Embeddings;

internal class OllamaEmbeddingGenerator : IEmbeddingGenerator
{
    private readonly HttpClient _client;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OllamaEmbeddingGenerator> _logger;

    public ModelsEnvironment Environment => ModelsEnvironment.Development;

    public OllamaEmbeddingGenerator(IHttpClientFactory factory, ILogger<OllamaEmbeddingGenerator> logger,
        IConfiguration configuration)
    {
        _client = factory.CreateClient("Ollama-Client");
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Vector?> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var request = new OllamaEmbedRequest(_configuration["Ollama:EmbeddingModel"]!, text);

        HttpResponseMessage response;
        try
        {
            response = await _client.PostAsJsonAsync("/api/embed", request, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new EmbeddingGenerationException("Embedding provider could not be reached.", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Embedding request failed with status {Status}: {Message}",
                (int)response.StatusCode, body);
            throw new EmbeddingGenerationException(
                $"Embedding provider returned status {(int)response.StatusCode}.");
        }

        var result = await response.Content.ReadFromJsonAsync<OllamaEmbedResponse>(cancellationToken);
        var vector = result?.Embeddings is { Length: > 0 } ? result.Embeddings[0] : null;
        if (vector is null || vector.Length == 0)
            throw new EmbeddingGenerationException("Embedding provider returned an empty embedding.");

        return new Vector(vector);
    }
}

public class OllamaEmbedResponse
{
    [JsonPropertyName("model")] public string Model { get; set; } = string.Empty;
    [JsonPropertyName("embeddings")] public float[][] Embeddings { get; init; } = [];
}

public class OllamaEmbedRequest
{
    [JsonPropertyName("model")] public string Model { get; init; } = default!;
    [JsonPropertyName("input")] public string Input { get; init; } = default!;

    public OllamaEmbedRequest(string model, string input)
    {
        Model = model;
        Input = input;
    }
}
