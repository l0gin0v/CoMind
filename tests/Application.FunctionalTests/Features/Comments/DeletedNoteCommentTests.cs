using CoMind.Application.Features.Comments.Commands.CreateComment;
using CoMind.Application.Features.Comments.Commands.DeleteComment;
using CoMind.Application.Features.Comments.Commands.RestoreComment;
using CoMind.Application.Features.Comments.Commands.UpdateComment;
using CoMind.Application.Features.Comments.Queries.GetArchivedComments;
using CoMind.Application.Features.Comments.Queries.GetComments;
using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.Features.Notes.Commands.DeleteNote;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Exceptions;

namespace CoMind.Application.FunctionalTests.Features.Comments;

[Collection(FunctionalTestCollection.Name)]
public sealed class DeletedNoteCommentTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task CreateComment_ShouldRejectDeletedNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        await Mediator.Send(new DeleteNoteCommand(noteId), ct);

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(
                new CreateCommentCommand(noteId, "New comment"), ct));
    }

    [Fact]
    public async Task UpdateComment_ShouldRejectDeletedParentNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Original"), ct);

        await Mediator.Send(new DeleteNoteCommand(noteId), ct);

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(
                new UpdateCommentCommand(commentId, "Updated"), ct));
    }

    [Fact]
    public async Task DeleteComment_ShouldRejectDeletedParentNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Comment"), ct);

        await Mediator.Send(new DeleteNoteCommand(noteId), ct);

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(new DeleteCommentCommand(commentId), ct));
    }

    [Fact]
    public async Task RestoreComment_ShouldRejectDeletedParentNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Comment"), ct);

        await Mediator.Send(new DeleteCommentCommand(commentId), ct);
        await Mediator.Send(new DeleteNoteCommand(noteId), ct);

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(new RestoreCommentCommand(commentId), ct));
    }

    [Fact]
    public async Task GetComments_ShouldStillReturnCommentsOfDeletedNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Comment"), ct);

        await Mediator.Send(new DeleteNoteCommand(noteId), ct);

        var comments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        Assert.Equal(commentId, Assert.Single(comments).Id);
    }

    [Fact]
    public async Task GetArchivedComments_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;

        SetUser($"owner-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        SetUser($"another-user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Mediator.Send(new GetArchivedCommentsQuery(noteId), ct));
    }
}
