using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoMind.Infrastructure.Data.Configurations;

public class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.HasKey(n => n.Id);

        builder.Property(n => n.UserId)
            .IsRequired();

        builder.Property(n => n.Title)
            .HasConversion(
                title => title.Value,
                value => NoteTitle.Create(value))
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(n => n.Content)
            .HasConversion(
                content => content.Markdown,
                value => NoteContent.Create(value))
            .IsRequired();

        builder.Property(n => n.TagId)
            .IsRequired(false);

        builder.HasOne(n => n.Tag)
            .WithMany()
            .HasForeignKey(n => n.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(n => n.SyncVersion)
            .HasField("_syncVersion")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(
                version => version.Value,
                value => SyncVersion.From(value))
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasIndex(n => n.UserId);
        builder.HasIndex(n => n.TagId);
    }
}
