using CoMind.Domain.Entities;
using CoMind.Infrastructure.Data;
using CoMind.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests.Data.Repositories;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class CommentRepositoryTests(PostgresDatabaseFixture fixture)
{
    [Fact]
    public async Task AddAsync_ShouldPersistComment()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        await using var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var note = Note.Create(userId, "Test note", "Note content", noteId);
        await context.Notes.AddAsync(note, TestContext.Current.CancellationToken);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var comment = Comment.Create(note, userId, "Test comment", commentId);
        var repository = new CommentRepository(context);

        await repository.AddAsync(comment, TestContext.Current.CancellationToken);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var saved = await context.Comments
            .AsNoTracking()
            .SingleAsync(x => x.Id == commentId, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("Test comment", saved.Content);
        Assert.Equal(noteId, saved.NoteId);
        Assert.Equal(userId, saved.AuthorId);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnComment_WhenExists()
    {
        var (noteId, commentId, userId) = await SeedCommentAsync("Existing comment");

        await using var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var repository = new CommentRepository(context);

        var result = await repository.GetByIdAsync(
            commentId,
            TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(commentId, result.Id);
        Assert.Equal(noteId, result.NoteId);
        Assert.Equal(userId, result.AuthorId);
        Assert.Equal("Existing comment", result.Content);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenCommentDoesNotExist()
    {
        await using var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var repository = new CommentRepository(context);

        var result = await repository.GetByIdAsync(
            Guid.NewGuid(),
            TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByNoteIdAsync_ShouldReturnOnlyCommentsOfSpecifiedNote()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var firstNoteId = Guid.NewGuid();
        var secondNoteId = Guid.NewGuid();

        await using (var seedContext = new ApplicationDbContext(
                         fixture.CreateDbContextOptions()))
        {
            var firstNote = Note.Create(userId, "First note", "Content", firstNoteId);
            var secondNote = Note.Create(userId, "Second note", "Content", secondNoteId);

            await seedContext.Notes.AddRangeAsync(firstNote, secondNote);
            await seedContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            await seedContext.Comments.AddRangeAsync(
                Comment.Create(firstNote, userId, "First comment"),
                Comment.Create(firstNote, userId, "Second comment"),
                Comment.Create(secondNote, userId, "Other note comment"));

            await seedContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var repository = new CommentRepository(context);

        var result = await repository.GetByNoteIdAsync(
            firstNoteId,
            TestContext.Current.CancellationToken);

        Assert.Equal(2, result.Count);
        Assert.All(result, comment => Assert.Equal(firstNoteId, comment.NoteId));
    }

    [Fact]
    public async Task GetByNoteIdAsync_ShouldReturnEmpty_WhenNoteHasNoComments()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();

        await using (var seedContext = new ApplicationDbContext(
                         fixture.CreateDbContextOptions()))
        {
            await seedContext.Notes.AddAsync(Note.Create(userId, "Empty note", "Content", noteId), TestContext.Current.CancellationToken);

            await seedContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var repository = new CommentRepository(context);

        var result = await repository.GetByNoteIdAsync(
            noteId,
            TestContext.Current.CancellationToken);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Update_ShouldPersistChanges()
    {
        var (noteId, commentId, userId) = await SeedCommentAsync("Original comment");

        await using (var context = new ApplicationDbContext(
                         fixture.CreateDbContextOptions()))
        {
            var repository = new CommentRepository(context);

            var comment = await repository.GetByIdAsync(
                commentId,
                TestContext.Current.CancellationToken);

            Assert.NotNull(comment);

            var note = await context.Notes
                .SingleAsync(x => x.Id == noteId, cancellationToken: TestContext.Current.CancellationToken);

            comment.UpdateContent("Updated comment", userId, note);

            repository.Update(comment);

            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var verificationContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var updated = await verificationContext.Comments
            .AsNoTracking()
            .SingleAsync(x => x.Id == commentId, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("Updated comment", updated.Content);
    }

    private async Task<(Guid NoteId, Guid CommentId, string UserId)> SeedCommentAsync(
        string content)
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        await using var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var note = Note.Create(userId, "Test note", "Note content", noteId);
        await context.Notes.AddAsync(note);
        await context.SaveChangesAsync();

        var comment = Comment.Create(note, userId, content, commentId);
        await context.Comments.AddAsync(comment);
        await context.SaveChangesAsync();

        return (noteId, commentId, userId);
    }
}
