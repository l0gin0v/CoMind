using CoMind.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoMind.Infrastructure.Data.Configurations;

public sealed class ProcessedSyncOperationConfiguration
    : IEntityTypeConfiguration<ProcessedSyncOperationEntity>
{
    public void Configure(EntityTypeBuilder<ProcessedSyncOperationEntity> builder)
    {
        builder.ToTable("ProcessedSyncOperations");

        builder.HasKey(x => x.OperationId);

        builder.Property(x => x.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(x => x.PayloadHash)
            .IsRequired()
            .HasMaxLength(64)
            .IsFixedLength();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ErrorCode)
            .HasMaxLength(100);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(1000);

        builder.Property(x => x.ProcessedAt)
            .IsRequired();

        builder.HasIndex(x => x.UserId);
    }
}
