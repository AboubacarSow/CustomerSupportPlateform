using CustomerSupportPlateform.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupportPlateform.Application.KnowledgeDocuments.EventHandlers;

/// <summary>
/// Runs the ingestion pipeline for a newly created document:
/// extract -> clean -> chunk -> embed -> persist, then marks the document indexed.
/// Any failure marks the document Failed with the reason, so it never stays stuck in Indexing.
/// </summary>
public class KnowledgeDocumentCreatedEventHandler(IEnumerable<IEmbeddingGenerator> embeddingGenerators,
    IEnumerable<IContentExtractor> contentExtractors, IContentCleaner cleaner, IContentChunker chunker,
    ILogger<KnowledgeDocumentCreatedEventHandler> logger, IApplicationDbContext dbContext, IBlobStorage blobStorage)
    : INotificationHandler<KnowledgeDocumentCreatedEvent>
{
    private readonly IEmbeddingGenerator? _embeddingGenerator = embeddingGenerators.FirstOrDefault();
    private readonly IEnumerable<IContentExtractor> _contentExtractors = contentExtractors;
    private readonly IContentCleaner _cleaner = cleaner;
    private readonly IContentChunker _chunker = chunker;
    private readonly IApplicationDbContext _dbContext = dbContext;
    private readonly ILogger<KnowledgeDocumentCreatedEventHandler> _logger = logger;
    private readonly IBlobStorage _blobStorage = blobStorage;

    public async Task Handle(KnowledgeDocumentCreatedEvent notification, CancellationToken cancellationToken)
    {
        var document = await _dbContext.KnowledgeDocuments
            .FirstOrDefaultAsync(d => d.Id == notification.DocumentId, cancellationToken)
            ?? throw new KnowledgeDocumentNotFoundException(
                $"KnowledgeDocument with Id: {notification.DocumentId} not found");

        try
        {
            document.MarkAsIndexing();
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Start indexing document {DocumentId}", document.Id);

            var extractor = _contentExtractors.FirstOrDefault(e => e.Format == notification.ContentType)
                ?? throw new NotSupportedException($"No extractor for content type '{notification.ContentType}'.");

            if (_embeddingGenerator is null)
                throw new InvalidOperationException("No embedding generator is registered.");

            await using var contentStream = await _blobStorage.DownloadAsync(notification.LocalPath, cancellationToken);
            var content = _cleaner.Clean(extractor.ExtractContent(contentStream));
            var chunks = _chunker.Chunk(content, notification.ContentType);

            if (chunks.Count == 0)
                throw new InvalidOperationException("Document produced no indexable chunks.");

            var index = 0;
            foreach (var chunk in chunks)
            {
                var embeddedVector = await _embeddingGenerator.GenerateEmbeddingAsync(chunk, cancellationToken);
                if (embeddedVector is null)
                    throw new EmbeddingGenerationException("Embedding provider returned an empty embedding.");

                _dbContext.Add(DocumentChunk.CreateNew(index++, document.Id, chunk, embeddedVector, document.Language));
            }

            document.MarkAsIndexed();
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Document {DocumentId} indexed with {ChunkCount} chunks", document.Id, chunks.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Indexing document {DocumentId} failed", document.Id);
            document.MarkAsFailed(ex.Message);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}

public class KnowledgeDocumentContentUpgradedEventHandler(IEnumerable<IEmbeddingGenerator> embeddingGenerators,
    IEnumerable<IContentExtractor> contentExtractors, IContentCleaner cleaner, IContentChunker chunker,
    ILogger<KnowledgeDocumentContentUpgradedEventHandler> logger, IApplicationDbContext dbContext, IBlobStorage blobStorage)
    : INotificationHandler<KnowledgeDocumentContentUpgradedEvent>
{
    private readonly IEmbeddingGenerator? _embeddingGenerator = embeddingGenerators.FirstOrDefault();
    private readonly IEnumerable<IContentExtractor> _contentExtractors = contentExtractors;
    private readonly IContentCleaner _cleaner = cleaner;
    private readonly IContentChunker _chunker = chunker;
    private readonly IApplicationDbContext _dbContext = dbContext;
    private readonly ILogger<KnowledgeDocumentContentUpgradedEventHandler> _logger = logger;
    private readonly IBlobStorage _blobStorage = blobStorage;

    public async Task Handle(KnowledgeDocumentContentUpgradedEvent notification, CancellationToken cancellationToken)
    {
        var document = await _dbContext.KnowledgeDocuments
            .FirstOrDefaultAsync(d => d.Id == notification.DocumentId, cancellationToken)
            ?? throw new KnowledgeDocumentNotFoundException(
                $"KnowledgeDocument with Id: {notification.DocumentId} not found");

        try
        {
            document.MarkAsIndexing();
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Start re-indexing document {DocumentId}", document.Id);

            var extractor = _contentExtractors.FirstOrDefault(e => e.Format == notification.ContentType)
                ?? throw new NotSupportedException($"No extractor for content type '{notification.ContentType}'.");

            if (_embeddingGenerator is null)
                throw new InvalidOperationException("No embedding generator is registered.");

            await using var contentStream = await _blobStorage.DownloadAsync(notification.LocalPath, cancellationToken);
            var content = _cleaner.Clean(extractor.ExtractContent(contentStream));
            var chunks = _chunker.Chunk(content, notification.ContentType);

            if (chunks.Count == 0)
                throw new InvalidOperationException("Document produced no indexable chunks.");

            var oldChunks = await _dbContext.Chunks
                .Where(x => x.DocumentId == document.Id)
                .ToListAsync(cancellationToken);

            _dbContext.RemoveRange(oldChunks);

            var index = 0;
            foreach (var chunk in chunks)
            {
                var embeddedVector = await _embeddingGenerator.GenerateEmbeddingAsync(chunk, cancellationToken);
                if (embeddedVector is null)
                    throw new EmbeddingGenerationException("Embedding provider returned an empty embedding.");

                _dbContext.Add(DocumentChunk.CreateNew(index++, document.Id, chunk, embeddedVector, document.Language));
            }

            document.MarkAsIndexed();
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Document {DocumentId} re-indexed with {ChunkCount} chunks", document.Id, chunks.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Re-indexing document {DocumentId} failed", document.Id);
            document.MarkAsFailed(ex.Message);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
