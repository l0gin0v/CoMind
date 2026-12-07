using CoMind.Domain.Entities;
using CoMind.Infrastructure.Data;
using CoMind.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests.Data.Repositories;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class NoteRepositoryTests(PostgresDatabaseFixture fixture)
{
    private static readonly CancellationToken CancellationToken = TestContext.Current.CancellationToken;

    [Fact]
    public async Task AddAsync_ShouldPersistNote()
    {
        var note = CreateNote();

        await using (var context = new ApplicationDbContext(fixture.CreateDbContextOptions()))
        {
            var repository = new NoteRepository(context);

            await repository.AddAsync(note, CancellationToken);
            await context.SaveChangesAsync(CancellationToken);
        }

        await using var verificationContext =
            new ApplicationDbContext(fixture.CreateDbContextOptions());

        var savedNote = await verificationContext.Notes
            .SingleOrDefaultAsync(n => n.Id == note.Id, CancellationToken);

        Assert.NotNull(savedNote);
        Assert.Equal(note.Title.Value, savedNote.Title.Value);
        Assert.Equal(note.Content.Markdown, savedNote.Content.Markdown);
        Assert.Equal(note.UserId, savedNote.UserId);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNote_WhenItExists()
    {
        var note = CreateNote();
        await SeedNoteAsync(note);

        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new NoteRepository(context);

        var result = await repository.GetByIdAsync(note.Id, CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(note.Id, result.Id);
        Assert.Equal(note.UserId, result.UserId);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenNoteDoesNotExist()
    {
        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new NoteRepository(context);

        var result = await repository.GetByIdAsync(Guid.NewGuid(), CancellationToken);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByUserIdAsync_ShouldReturnOnlyNotesOfRequestedUser()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var anotherUserId = $"user-{Guid.NewGuid():N}";

        var firstNote = CreateNote(userId);
        var secondNote = CreateNote(userId);
        var anotherUsersNote = CreateNote(anotherUserId);

        await SeedNotesAsync(firstNote, secondNote, anotherUsersNote);

        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new NoteRepository(context);

        var result = await repository.GetByUserIdAsync(userId, CancellationToken);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, n => n.Id == firstNote.Id);
        Assert.Contains(result, n => n.Id == secondNote.Id);
        Assert.DoesNotContain(result, n => n.Id == anotherUsersNote.Id);
    }

    [Fact]
    public async Task GetByUserIdAsync_ShouldReturnEmptyList_WhenUserHasNoNotes()
    {
        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new NoteRepository(context);

        var result = await repository.GetByUserIdAsync(
            $"user-{Guid.NewGuid():N}",
            CancellationToken);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Update_ShouldPersistChanges()
    {
        var note = CreateNote();
        await SeedNoteAsync(note);

        await using (var context = new ApplicationDbContext(fixture.CreateDbContextOptions()))
        {
            var repository = new NoteRepository(context);
            var loadedNote = await repository.GetByIdAsync(note.Id, CancellationToken);

            Assert.NotNull(loadedNote);

            loadedNote.UpdateTitle("Updated title");
            loadedNote.UpdateContent("Updated content");

            repository.Update(loadedNote);

            await context.SaveChangesAsync(CancellationToken);
        }

        await using var verificationContext =
            new ApplicationDbContext(fixture.CreateDbContextOptions());

        var updatedNote = await verificationContext.Notes
            .SingleAsync(n => n.Id == note.Id, CancellationToken);

        Assert.Equal("Updated title", updatedNote.Title.Value);
        Assert.Equal("Updated content", updatedNote.Content.Markdown);
    }

    private async Task SeedNoteAsync(Note note)
    {
        await SeedNotesAsync(note);
    }

    private async Task SeedNotesAsync(params Note[] notes)
    {
        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());

        await context.Notes.AddRangeAsync(notes, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);
    }

    private static Note CreateNote(string? userId = null)
    {
        return Note.Create(
            userId ?? $"user-{Guid.NewGuid():N}",
            "Test note",
            "Test content");
    }
}
