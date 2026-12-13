using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoMind.Infrastructure.Data.Configurations;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.UserId)
            .IsRequired();

        builder.Property(t => t.Name)
            .HasConversion(
                name => name.Value,
                value => TagName.Create(value))
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(t => t.Color)
            .HasConversion(
                color => color!.Code,
                value => Color.From(value))
            .HasMaxLength(7)
            .IsRequired(false);

        builder.Property(t => t.SyncVersion)
            .HasField("_syncVersion")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                version => version.Value,
                value => SyncVersion.From(value))
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasIndex(t => t.UserId);
    }
}
