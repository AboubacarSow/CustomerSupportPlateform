using CustomerSupportPlateform.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Pgvector.EntityFrameworkCore;

namespace CustomerSupportPlateform.Infrastructure.PromptPreparation;


internal class VectorSearchSimilarity(ApplicationDbContext context, IConfiguration configuration,
    ILogger<VectorSearchSimilarity> logger) : IVectorSearchSimilarity
{
    private readonly ApplicationDbContext _dbContext = context;
    private readonly ILogger<VectorSearchSimilarity> _logger = logger;
    private readonly int _topK = configuration.GetValue("Rag:TopK", 4);
    private readonly double _maxDistance = configuration.GetValue("Rag:MaxDistance", 0.35);

    public async Task<List<RetrievedChunk>> SearchAsync(Vector queryVector, string queryString,
        CancellationToken cancellationToken = default)
    {
        var language = LanguageDetector.Detect(queryString);

        var candidates = await _dbContext.Chunks
            .Where(c => c.Language == language && c.Embedding != null)
            .Select(c => new { c.Chunk, Distance = c.Embedding!.CosineDistance(queryVector) })
            .OrderBy(c => c.Distance)
            .Take(_topK)
            .ToListAsync(cancellationToken);

        var relevant = candidates
            .Where(c => c.Distance <= _maxDistance)
            .Select(c => new RetrievedChunk(c.Chunk, c.Distance))
            .ToList();

        if (relevant.Count == 0)
        {
            _logger.LogInformation(
                "No chunk passed the relevance threshold ({MaxDistance}) for language {Language}; closest distance was {Closest}",
                _maxDistance, language, candidates.Count > 0 ? candidates[0].Distance : double.NaN);
        }

        return relevant;
    }
}
