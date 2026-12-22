using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CustomerSupportPlateform.Infrastructure.ChatCompletions;


internal class OllamaChatCompletion : IChatCompletion
{
    private readonly HttpClient _client;
    private readonly IConfiguration _configuration;
    private readonly IApplicationDbContext _dbContext;
    private readonly ILogger<OllamaChatCompletion> _logger;

    public ModelsEnvironment Environment => ModelsEnvironment.Development;

    public OllamaChatCompletion(IHttpClientFactory factory, ILogger<OllamaChatCompletion> logger,
        IConfiguration configuration, IApplicationDbContext dbContext)
    {
        _client = factory.CreateClient("Ollama-Client");
        _configuration = configuration;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<string> RequestAsync(Guid sessionId, List<string> context, string question,
        CancellationToken cancellationToken = default)
    {
        var systemContent = _configuration["PromptSetting:System"]
            ?? throw new InvalidOperationException("PromptSetting:System is not configured.");
        var maxHistoryMessages = _configuration.GetValue("Rag:MaxHistoryMessages", 20);

        var contextAsString = string.Join("\n\n---\n\n", context);
        var systemContentWithContext =
            $"{systemContent}\n\n[Factual Context]:\n{contextAsString}";

        var session = await _dbContext.Sessions.FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
        if (session is null)
        {
            session = Session.CreateNew(sessionId, null, null);
            _dbContext.Add(session);
        }

        // History: a single list, oldest first, roles interleaved — the shape a chat model expects.
        var history = await _dbContext.ConversationMessages
            .AsNoTracking()
            .Where(m => m.SessionId == sessionId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(maxHistoryMessages)
            .ToListAsync(cancellationToken);

        history.Reverse();

        var requestMessages = new List<Message>
        {
            new("system", systemContentWithContext)
        };

        requestMessages.AddRange(history
            .Where(m => m.Role is "user" or "assistant")
            .Select(m => new Message(m.Role, m.Content)));

        requestMessages.Add(new("user", question));

        var request = new OllamaChatRequest(
            _configuration["Ollama:ChatModel"]!,
            false,
            false,
            [.. requestMessages]);

        _logger.LogInformation("Chat request: session {SessionId}, {MessageCount} messages, {ContextChunks} context chunks",
            sessionId, requestMessages.Count, context.Count);

        HttpResponseMessage response;
        try
        {
            response = await _client.PostAsJsonAsync("api/chat", request, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new ChatCompletionException("Chat provider could not be reached.", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("ChatCompletion request failed with status {Status}: {Message}",
                (int)response.StatusCode, body);
            throw new ChatCompletionException($"Chat provider returned status {(int)response.StatusCode}.");
        }

        var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken);
        var answer = result?.Message?.Content ?? string.Empty;

        _dbContext.Add(ConversationMessage.CreateNew(sessionId, "user", question));
        _dbContext.Add(ConversationMessage.CreateNew(sessionId, "assistant", answer));
        session.RegisterMessage();
        session.RegisterMessage();
        session.SetTitleIfEmpty(question);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return answer;
    }
}

public class OllamaChatRequest
{
    [JsonPropertyName("model")] public string Model { get; init; }
    [JsonPropertyName("stream")] public bool Stream { get; init; }
    [JsonPropertyName("messages")] public Message[] Messages { get; init; }
    [JsonPropertyName("think")] public bool Think { get; init; }

    public OllamaChatRequest(string model, bool stream, bool think, Message[] messages)
    {
        Model = model;
        Stream = stream;
        Think = think;
        Messages = messages;
    }
}

public class OllamaChatResponse
{
    [JsonPropertyName("message")] public Message Message { get; init; } = default!;
    [JsonPropertyName("model")] public string Model { get; init; } = string.Empty;
}

public class Message
{
    [JsonPropertyName("role")] public string Role { get; init; }
    [JsonPropertyName("content")] public string Content { get; init; }

    public Message(string role, string content)
    {
        Role = role;
        Content = content;
    }
}
