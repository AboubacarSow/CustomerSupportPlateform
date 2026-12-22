using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomerSupportPlateform.Infrastructure.Persistence.Configurations;

public class KnowledgeDocumentConfiguration : IEntityTypeConfiguration<KnowledgeDocument>
{
    public void Configure(EntityTypeBuilder<KnowledgeDocument> builder)
    {
        builder.HasKey(k => k.Id);

        builder.Property(k => k.Language)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(k => k.Status)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(k => k.Title)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(k => k.Description)
            .HasMaxLength(2000);

        builder.HasIndex(k => k.Status);
        builder.HasIndex(k => k.Language);
    }
}
