using CoMind.Application.Features.Comments.Commands.CreateComment;
using CoMind.Application.Features.Comments.Commands.DeleteComment;
using CoMind.Application.Features.Comments.Commands.RestoreComment;
using CoMind.Application.Features.Comments.Commands.UpdateComment;
using CoMind.Application.Features.Comments.Queries.GetArchivedComments;
using CoMind.Application.Features.Comments.Queries.GetComments;
using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Exceptions;

namespace CoMind.Application.FunctionalTests.Features.Comments;

[Collection(FunctionalTestCollection.Name)]
public sealed class UpdateDeleteRestoreCommentTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task UpdateComment_ShouldUpdateContentForAuthor()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Original"), ct);

        await Mediator.Send(
            new UpdateCommentCommand(commentId, "Updated"), ct);

        var comments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        Assert.Equal("Updated", Assert.Single(comments).Content);
    }

    [Fact]
    public async Task UpdateComment_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;
        var authorId = $"author-{Guid.NewGuid():N}";
        SetUser(authorId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Original"), ct);

        SetUser($"another-user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(
                new UpdateCommentCommand(commentId, "Unauthorized update"), ct));

        SetUser(authorId);

        var comments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        Assert.Equal("Original", Assert.Single(comments).Content);
    }

    [Fact]
    public async Task DeleteComment_ShouldMoveCommentToArchive()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Comment"), ct);

        await Mediator.Send(new DeleteCommentCommand(commentId), ct);

        var activeComments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        var archivedComments = await Mediator.Send(
            new GetArchivedCommentsQuery(noteId), ct);

        Assert.Empty(activeComments);
        Assert.Equal(commentId, Assert.Single(archivedComments).Id);
    }

    [Fact]
    public async Task DeleteComment_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;
        var authorId = $"author-{Guid.NewGuid():N}";
        SetUser(authorId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Comment"), ct);

        SetUser($"another-user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(new DeleteCommentCommand(commentId), ct));

        SetUser(authorId);

        var comments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        Assert.Single(comments);
    }

    [Fact]
    public async Task RestoreComment_ShouldReturnCommentToActiveList()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Comment"), ct);

        await Mediator.Send(new DeleteCommentCommand(commentId), ct);
        await Mediator.Send(new RestoreCommentCommand(commentId), ct);

        var activeComments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        var archivedComments = await Mediator.Send(
            new GetArchivedCommentsQuery(noteId), ct);

        Assert.Equal(commentId, Assert.Single(activeComments).Id);
        Assert.Empty(archivedComments);
    }

    [Fact]
    public async Task RestoreComment_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;
        var authorId = $"author-{Guid.NewGuid():N}";
        SetUser(authorId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Comment"), ct);

        await Mediator.Send(new DeleteCommentCommand(commentId), ct);

        SetUser($"another-user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<DomainException>(() =>
            Mediator.Send(new RestoreCommentCommand(commentId), ct));

        SetUser(authorId);

        var archivedComments = await Mediator.Send(
            new GetArchivedCommentsQuery(noteId), ct);

        Assert.Contains(archivedComments, comment => comment.Id == commentId);
    }

    [Fact]
    public async Task UpdateComment_ShouldRejectMissingComment()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Mediator.Send(
                new UpdateCommentCommand(Guid.NewGuid(), "Content"), ct));
    }
}
