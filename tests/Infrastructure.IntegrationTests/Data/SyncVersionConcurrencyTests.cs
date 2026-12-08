using CoMind.Domain.Entities;
using CoMind.Domain.ValueObjects;
using CoMind.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests.Data;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class SyncVersionConcurrencyTests(PostgresDatabaseFixture fixture)
{
    [Fact]
    public async Task Note_ShouldThrowConcurrencyException_WhenVersionWasChangedByAnotherContext()
    {
        var noteId = Guid.NewGuid();
        var userId = $"user-{Guid.NewGuid():N}";
        var ct = TestContext.Current.CancellationToken;

        await using var seedContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var note = Note.Create(userId, "Original title", "Content", noteId);
        seedContext.Notes.Add(note);
        await seedContext.SaveChangesAsync(ct);

        await using var firstContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());
        await using var secondContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var firstNote = await firstContext.Notes.SingleAsync(x => x.Id == noteId, ct);

        await secondContext.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Notes\" SET \"SyncVersion\" = \"SyncVersion\" + 1 WHERE \"Id\" = {noteId}",
            ct);

        firstContext.Entry(firstNote)
            .Property(nameof(Note.Title))
            .CurrentValue = NoteTitle.Create("Changed title");

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => firstContext.SaveChangesAsync(ct));
    }

    [Fact]
    public async Task Tag_ShouldThrowConcurrencyException_WhenVersionWasChangedByAnotherContext()
    {
        var tagId = Guid.NewGuid();
        var userId = $"user-{Guid.NewGuid():N}";
        var ct = TestContext.Current.CancellationToken;

        await using var seedContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var tag = Tag.Create(userId, "Original tag", id: tagId);
        seedContext.Tags.Add(tag);
        await seedContext.SaveChangesAsync(ct);

        await using var firstContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());
        await using var secondContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var firstTag = await firstContext.Tags.SingleAsync(x => x.Id == tagId, ct);

        await secondContext.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Tags\" SET \"SyncVersion\" = \"SyncVersion\" + 1 WHERE \"Id\" = {tagId}",
            ct);

        firstContext.Entry(firstTag)
            .Property(nameof(Tag.Name))
            .CurrentValue = TagName.Create("Changed tag");

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => firstContext.SaveChangesAsync(ct));
    }

    [Fact]
    public async Task Comment_ShouldThrowConcurrencyException_WhenVersionWasChangedByAnotherContext()
    {
        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();
        var userId = $"user-{Guid.NewGuid():N}";
        var ct = TestContext.Current.CancellationToken;

        await using var seedContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var note = Note.Create(userId, "Note", "Content", noteId);
        var comment = Comment.Create(note, userId, "Original comment", commentId);

        seedContext.Notes.Add(note);
        seedContext.Comments.Add(comment);
        await seedContext.SaveChangesAsync(ct);

        await using var firstContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());
        await using var secondContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var firstComment = await firstContext.Comments
            .SingleAsync(x => x.Id == commentId, ct);

        await secondContext.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Comments\" SET \"SyncVersion\" = \"SyncVersion\" + 1 WHERE \"Id\" = {commentId}",
            ct);

        firstContext.Entry(firstComment)
            .Property(nameof(Comment.Content))
            .CurrentValue = "Changed comment";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => firstContext.SaveChangesAsync(ct));
    }
}
