using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomerSupportPlateform.Infrastructure.Persistence.Configurations;

public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.UserId).HasMaxLength(450);
        builder.Property(s => s.ClientId).HasMaxLength(128);
        builder.Property(s => s.Title).HasMaxLength(200);

        builder.HasIndex(s => s.UserId);
        builder.HasIndex(s => s.ClientId);
    }
}
