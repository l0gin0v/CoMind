using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.Features.Notes.Commands.DeleteNote;
using CoMind.Application.Features.Notes.Commands.RestoreNote;
using CoMind.Application.Features.Notes.Queries.GetNotes;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Exceptions;

namespace CoMind.Application.FunctionalTests.Features.Notes;

[Collection(FunctionalTestCollection.Name)]
public sealed class DeleteRestoreNoteTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task DeleteNote_ShouldHideNoteFromGetNotes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note to delete", "Content"),
            cancellationToken);

        await Mediator.Send(
            new DeleteNoteCommand(noteId),
            cancellationToken);

        var notes = await Mediator.Send(
            new GetNotesQuery(),
            cancellationToken);

        Assert.DoesNotContain(notes, note => note.Id == noteId);
    }

    [Fact]
    public async Task DeleteNote_ShouldRejectAnotherUsersRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        var anotherUserId = $"user-{Guid.NewGuid():N}";

        SetUser(ownerId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Protected note", "Content"),
            cancellationToken);

        SetUser(anotherUserId);

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(
                new DeleteNoteCommand(noteId),
                cancellationToken));

        SetUser(ownerId);

        var notes = await Mediator.Send(
            new GetNotesQuery(),
            cancellationToken);

        Assert.Contains(notes, note => note.Id == noteId);
    }

    [Fact]
    public async Task RestoreNote_ShouldMakeDeletedNoteVisibleAgain()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note to restore", "Content"),
            cancellationToken);

        await Mediator.Send(
            new DeleteNoteCommand(noteId),
            cancellationToken);

        await Mediator.Send(
            new RestoreNoteCommand(noteId),
            cancellationToken);

        var notes = await Mediator.Send(
            new GetNotesQuery(),
            cancellationToken);

        Assert.Contains(notes, note => note.Id == noteId);
    }

    [Fact]
    public async Task RestoreNote_ShouldRejectAnotherUsersRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        var anotherUserId = $"user-{Guid.NewGuid():N}";

        SetUser(ownerId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Protected note", "Content"),
            cancellationToken);

        await Mediator.Send(
            new DeleteNoteCommand(noteId),
            cancellationToken);

        SetUser(anotherUserId);

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(
                new RestoreNoteCommand(noteId),
                cancellationToken));

        SetUser(ownerId);

        var notes = await Mediator.Send(
            new GetNotesQuery(),
            cancellationToken);

        Assert.DoesNotContain(notes, note => note.Id == noteId);
    }
}
