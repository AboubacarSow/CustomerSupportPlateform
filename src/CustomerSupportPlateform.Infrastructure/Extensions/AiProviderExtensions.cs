using CustomerSupportPlateform.Infrastructure.ChatCompletions;
using CustomerSupportPlateform.Infrastructure.Embeddings;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerSupportPlateform.Infrastructure.Extensions;

/// <summary>
/// Single place that decides which AI provider implementation is active.
/// Configuration: Ai:Provider = "Ollama" (default) | "OpenAI".
/// </summary>
public static class AiProviderExtensions
{
    public const string Ollama = "Ollama";
    public const string OpenAI = "OpenAI";

    public static IServiceCollection AddAiProvider(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Ai:Provider"] ?? Ollama;

        if (string.Equals(provider, OpenAI, StringComparison.OrdinalIgnoreCase))
        {
            services.AddTransient<IChatCompletion, OpenAiChatCompletion>();
            services.AddTransient<IEmbeddingGenerator, OpenAiEmbeddingGenerator>();
            return services;
        }

        if (!string.Equals(provider, Ollama, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Unknown Ai:Provider '{provider}'. Supported values: {Ollama}, {OpenAI}.");

        services.AddTransient<IChatCompletion, OllamaChatCompletion>();
        services.AddTransient<IEmbeddingGenerator, OllamaEmbeddingGenerator>();
        return services;
    }
}
