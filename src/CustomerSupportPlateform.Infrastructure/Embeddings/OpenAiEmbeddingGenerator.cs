using CustomerSupportPlateform.Domain.Exceptions;

namespace CustomerSupportPlateform.Infrastructure.Embeddings;

/// <summary>
/// Production embedding adapter placeholder. Registered only when Ai:Provider=OpenAI.
/// </summary>
internal class OpenAiEmbeddingGenerator : IEmbeddingGenerator
{
    public ModelsEnvironment Environment => ModelsEnvironment.Production;

    public Task<Vector?> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        => throw new EmbeddingGenerationException(
            "OpenAI embedding adapter is not implemented. Set Ai:Provider=Ollama or implement this adapter.");
}
