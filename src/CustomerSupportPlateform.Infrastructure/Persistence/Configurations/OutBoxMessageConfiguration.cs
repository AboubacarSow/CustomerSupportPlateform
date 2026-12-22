using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomerSupportPlateform.Infrastructure.Persistence.Configurations;

public class OutBoxMessageConfiguration : IEntityTypeConfiguration<OutBoxMessage>
{
    public void Configure(EntityTypeBuilder<OutBoxMessage> builder)
    {
        builder.HasKey(o => o.Id);

        builder.Property(o => o.Payload).IsRequired();
        builder.Property(o => o.EventType).HasMaxLength(1000).IsRequired();
        builder.Property(o => o.LastError).HasMaxLength(4000);

        // The processor polls this index: unprocessed rows that are due now.
        builder.HasIndex(o => new { o.IsProcessed, o.NextAttemptAt });
        builder.HasIndex(o => o.DeadLetteredAt);
    }
}
