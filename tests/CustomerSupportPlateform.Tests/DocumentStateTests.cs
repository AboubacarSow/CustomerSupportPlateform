using CustomerSupportPlateform.Domain.Constants;
using CustomerSupportPlateform.Domain.Entities;

namespace CustomerSupportPlateform.Tests;

public class DocumentStateTests
{
    [Fact]
    public void Create_StartsPendingAndRaisesCreatedEvent()
    {
        var document = KnowledgeDocument.Create("Title", "Desc", "file.md", "text/markdown",
            "/tmp/file.md", 100, Language.English);

        Assert.Equal(IndexStatus.Pending, document.Status);
        Assert.Null(document.IndexedAt);
        Assert.Single(document.DomainEvents);
    }

    [Fact]
    public void MarkAsIndexed_SetsTimestampAndClearsError()
    {
        var document = KnowledgeDocument.Create("Title", null, "file.md", "text/markdown",
            "/tmp/file.md", 100, Language.English);

        document.MarkAsFailed("embedding provider down");
        document.MarkAsIndexed();

        Assert.Equal(IndexStatus.Indexed, document.Status);
        Assert.NotNull(document.IndexedAt);
        Assert.Null(document.LastIndexError);
    }

    [Fact]
    public void UpgradeDocumentContent_ResetsToPendingSoReingestionIsVisible()
    {
        var document = KnowledgeDocument.Create("Old", null, "file.md", "text/markdown",
            "/tmp/file.md", 100, Language.English);
        document.MarkAsIndexed();

        document.UpgradeDocumentContent("New", "New desc", 200, "new-blob-key");

        Assert.Equal(IndexStatus.Pending, document.Status);
        Assert.Null(document.IndexedAt);
        Assert.Equal("New", document.Title);
        Assert.Equal("new-blob-key", document.StoragePath);
    }
}
