using CustomerSupportPlateform.Application.Chats.Features.Dtos;
using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace CustomerSupportPlateform.Application.Chats.Features.Commands.ChatCompletion;


public record ChatCompletionCommand(Guid SessionId, string Question, string? UserId = null,
    string? ClientId = null) : IRequest<ChatResponseDto>;

public class ChatCompletionCommandValidator : AbstractValidator<ChatCompletionCommand>
{
    public ChatCompletionCommandValidator()
    {
        RuleFor(c => c.SessionId)
            .NotEmpty()
            .WithMessage("SessionId is required");

        RuleFor(c => c.Question)
            .NotEmpty()
            .WithMessage("Question cannot be empty")
            .MaximumLength(2000)
            .WithMessage("Question must not exceed 2000 characters");
    }
}

public class ChatCompletionHandler(IEnumerable<IChatCompletion> chatHandlers,
    IEmbeddingGenerator generator,
    IVectorSearchSimilarity vectorSearch,
    IApplicationDbContext dbContext,
    IConfiguration configuration,
    ILogger<ChatCompletionHandler> logger) : IRequestHandler<ChatCompletionCommand, ChatResponseDto>
{
    private readonly string _noAnswerMessage =
        configuration["Rag:NoAnswerMessage"]
        ?? "I don't have information about that in the knowledge base. Please rephrase your question or contact our support team.";

    public async ValueTask<ChatResponseDto> Handle(ChatCompletionCommand request, CancellationToken cancellationToken)
    {
        var stopWatch = Stopwatch.StartNew();

        var session = await ResolveSessionAsync(request, cancellationToken);

        var embedding = await generator.GenerateEmbeddingAsync(request.Question, cancellationToken);
        logger.LogInformation("Embedding elapsed: {Elapsed} ms", stopWatch.ElapsedMilliseconds);

        if (embedding is null)
            return await PersistNoAnswerAsync(request, session, cancellationToken);

        stopWatch.Restart();
        var retrieved = await vectorSearch.SearchAsync(embedding, request.Question, cancellationToken);
        logger.LogInformation("Vector search elapsed: {Elapsed} ms, {Count} chunks kept",
            stopWatch.ElapsedMilliseconds, retrieved.Count);

        // No chunk was close enough: answer with the fallback instead of letting the model
        // hallucinate from irrelevant context.
        if (retrieved.Count == 0)
            return await PersistNoAnswerAsync(request, session, cancellationToken);

        stopWatch.Restart();
        var chatHandler = chatHandlers.FirstOrDefault()
            ?? throw new InvalidOperationException("No IChatCompletion implementation is registered.");

        var message = await chatHandler.RequestAsync(request.SessionId,
            retrieved.Select(c => c.Chunk).ToList(), request.Question, cancellationToken);
        logger.LogInformation("Chat response elapsed: {Elapsed} ms", stopWatch.ElapsedMilliseconds);

        return new(message);
    }

    private async Task<ChatResponseDto> PersistNoAnswerAsync(ChatCompletionCommand request, Session session,
        CancellationToken cancellationToken)
    {
        dbContext.Add(ConversationMessage.CreateNew(request.SessionId, "user", request.Question));
        dbContext.Add(ConversationMessage.CreateNew(request.SessionId, "assistant", _noAnswerMessage));

        session.RegisterMessage();
        session.RegisterMessage();

        await dbContext.SaveChangesAsync(cancellationToken);

        return new(_noAnswerMessage);
    }

    /// <summary>
    /// A session belongs to the authenticated user that created it, or to the anonymous client
    /// id that created it. A session created without an owner cannot be used by a stranger.
    /// </summary>
    private async Task<Session> ResolveSessionAsync(ChatCompletionCommand request,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.Sessions
            .FirstOrDefaultAsync(s => s.Id == request.SessionId, cancellationToken)
            ?? throw new NotFoundException($"Chat session {request.SessionId} was not found.");

        var isOwner = session.UserId is not null && session.UserId == request.UserId;
        var isAnonymousOwner = session.UserId is null
                               && !string.IsNullOrEmpty(session.ClientId)
                               && session.ClientId == request.ClientId;

        if (!isOwner && !isAnonymousOwner)
            throw new NotFoundException($"Chat session {request.SessionId} was not found.");

        return session;
    }
}
