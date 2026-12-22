using Pgvector;

namespace CustomerSupportPlateform.Application.Interfaces;

public interface IVectorSearchSimilarity
{
    Task<List<RetrievedChunk>> SearchAsync(Vector queryVector, string queryString,
        CancellationToken cancellationToken = default);
}

/// <summary>One chunk returned by the vector search, with the distance that produced it.</summary>
public record RetrievedChunk(string Chunk, double Distance);
