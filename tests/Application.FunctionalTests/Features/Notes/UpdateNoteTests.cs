using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.Features.Notes.Commands.UpdateNote;
using CoMind.Application.Features.Notes.Queries.GetNotes;
using CoMind.Application.Features.Tags.Commands.CreateTag;
using CoMind.Application.Features.Tags.Commands.DeleteTag;
using CoMind.Application.FunctionalTests.Common;

namespace CoMind.Application.FunctionalTests.Features.Notes;

[Collection(FunctionalTestCollection.Name)]
public sealed class UpdateNoteTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task UpdateNote_ShouldUpdateTitleAndContent()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Old title", "Old content"), ct);

        await Mediator.Send(
            new UpdateNoteCommand(noteId, "New title", "New content", null), ct);

        var notes = await Mediator.Send(new GetNotesQuery(), ct);
        var note = Assert.Single(notes);

        Assert.Equal("New title", note.Title);
        Assert.Equal("New content", note.Content);
    }

    [Fact]
    public async Task UpdateNote_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        SetUser(ownerId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Original", "Content"), ct);

        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Mediator.Send(
                new UpdateNoteCommand(noteId, "Changed", "Changed", null), ct));

        SetUser(ownerId);

        var notes = await Mediator.Send(new GetNotesQuery(), ct);
        var note = Assert.Single(notes);

        Assert.Equal("Original", note.Title);
        Assert.Equal("Content", note.Content);
    }

    [Fact]
    public async Task UpdateNote_ShouldAssignOwnTag()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var tagId = await Mediator.Send(
            new CreateTagCommand("Work", "#4CAF50"), ct);

        await Mediator.Send(
            new UpdateNoteCommand(noteId, "Note", "Content", tagId), ct);

        var notes = await Mediator.Send(new GetNotesQuery(), ct);
        Assert.Equal(tagId, Assert.Single(notes).TagId);
    }

    [Fact]
    public async Task UpdateNote_ShouldRejectAnotherUsersTag()
    {
        var ct = TestContext.Current.CancellationToken;
        var firstUserId = $"user-{Guid.NewGuid():N}";
        SetUser(firstUserId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        SetUser($"user-{Guid.NewGuid():N}");

        var tagId = await Mediator.Send(
            new CreateTagCommand("Foreign tag", "#4CAF50"), ct);

        SetUser(firstUserId);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Mediator.Send(
                new UpdateNoteCommand(noteId, "Note", "Content", tagId), ct));

        var notes = await Mediator.Send(new GetNotesQuery(), ct);
        Assert.Null(Assert.Single(notes).TagId);
    }

    [Fact]
    public async Task UpdateNote_ShouldRemoveExistingTag()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var tagId = await Mediator.Send(
            new CreateTagCommand("Work", "#4CAF50"), ct);

        await Mediator.Send(
            new UpdateNoteCommand(noteId, "Note", "Content", tagId), ct);

        await Mediator.Send(
            new UpdateNoteCommand(noteId, "Note", "Content", null), ct);

        var notes = await Mediator.Send(new GetNotesQuery(), ct);
        Assert.Null(Assert.Single(notes).TagId);
    }

    [Fact]
    public async Task UpdateNote_ShouldRejectMissingTag()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Mediator.Send(
                new UpdateNoteCommand(noteId, "Note", "Content", Guid.NewGuid()), ct));
    }

    [Fact]
    public async Task UpdateNote_ShouldRejectMissingNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Mediator.Send(
                new UpdateNoteCommand(Guid.NewGuid(), "Title", "Content", null), ct));
    }
    
    [Fact]
    public async Task UpdateNote_ShouldRejectDeletedTag()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var tagId = await Mediator.Send(
            new CreateTagCommand("Work", "#4CAF50"), ct);

        await Mediator.Send(new DeleteTagCommand(tagId), ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Mediator.Send(
                new UpdateNoteCommand(noteId, "Note", "Content", tagId), ct));

        var notes = await Mediator.Send(new GetNotesQuery(), ct);
        Assert.Null(Assert.Single(notes).TagId);
    }
}
