using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomerSupportPlateform.Infrastructure.Persistence.Configurations;

public class DocumentChunkConfiguration : IEntityTypeConfiguration<DocumentChunk>
{
    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.HasKey(c => c.Id);

        // Stored as text, same as KnowledgeDocument.Language, so re-ordering the enum
        // can never silently re-label existing chunks.
        builder.Property(c => c.Language)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.HasIndex(c => c.Language);

        builder.HasOne(c => c.Document)
            .WithMany()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(c => c.Embedding)
            .HasColumnType("vector(768)");
    }
}
