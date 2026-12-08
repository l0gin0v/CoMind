using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoMind.Infrastructure.Data.Configurations;

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Content)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(c => c.AuthorId)
            .IsRequired();

        builder.HasOne(c => c.Note)
            .WithMany()
            .HasForeignKey(c => c.NoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(c => c.SyncVersion)
            .HasField("_syncVersion")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                version => version.Value,
                value => SyncVersion.From(value))
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasIndex(c => c.NoteId);
        builder.HasIndex(c => c.AuthorId);
    }
}
