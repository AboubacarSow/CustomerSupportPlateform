using Pgvector;

namespace CustomerSupportPlateform.Application.Interfaces;

public interface IEmbeddingGenerator
{
    ModelsEnvironment Environment { get; }

    /// <summary>
    /// Generates an embedding for a single piece of text.
    /// Returns null only when the provider reports the text as unusable (empty).
    /// Transport/HTTP failures throw <see cref="EmbeddingGenerationException"/>.
    /// </summary>
    Task<Vector?> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default);
}
