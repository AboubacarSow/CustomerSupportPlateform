using CustomerSupportPlateform.Domain.Exceptions;

namespace CustomerSupportPlateform.Infrastructure.ChatCompletions;

/// <summary>
/// Production chat adapter placeholder. Registered only when Ai:Provider=OpenAI.
/// Intentionally not wired to a real endpoint: the target deployment is validated separately.
/// </summary>
internal class OpenAiChatCompletion : IChatCompletion
{
    public ModelsEnvironment Environment => ModelsEnvironment.Production;

    public Task<string> RequestAsync(Guid sessionId, List<string> context, string question,
        CancellationToken cancellationToken = default)
        => throw new ChatCompletionException(
            "OpenAI chat adapter is not implemented. Set Ai:Provider=Ollama or implement this adapter.");
}
