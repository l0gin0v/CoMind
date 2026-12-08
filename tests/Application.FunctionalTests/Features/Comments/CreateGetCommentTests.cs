using CoMind.Application.Features.Comments.Commands.CreateComment;
using CoMind.Application.Features.Comments.Queries.GetComments;
using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.FunctionalTests.Common;

namespace CoMind.Application.FunctionalTests.Features.Comments;

[Collection(FunctionalTestCollection.Name)]
public sealed class CreateGetCommentTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task CreateComment_ShouldCreateCommentForOwnNote()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "First comment"), ct);

        var comments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        var comment = Assert.Single(comments);

        Assert.Equal(commentId, comment.Id);
        Assert.Equal(noteId, comment.NoteId);
        Assert.Equal("First comment", comment.Content);
        Assert.Equal(userId, comment.AuthorId);
    }

    [Fact]
    public async Task CreateComment_ShouldRejectAnotherUsersNote()
    {
        var ct = TestContext.Current.CancellationToken;

        SetUser($"owner-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Private note", "Content"), ct);

        SetUser($"another-user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Mediator.Send(
                new CreateCommentCommand(noteId, "Unauthorized comment"), ct));
    }

    [Fact]
    public async Task CreateComment_ShouldRejectMissingNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Mediator.Send(
                new CreateCommentCommand(Guid.NewGuid(), "Comment"), ct));
    }

    [Fact]
    public async Task GetComments_ShouldReturnOnlyActiveComments()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var commentId = await Mediator.Send(
            new CreateCommentCommand(noteId, "Active comment"), ct);

        var comments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        var comment = Assert.Single(comments);
        Assert.Equal(commentId, comment.Id);
        Assert.Equal("Active comment", comment.Content);
    }

    [Fact]
    public async Task GetComments_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;

        SetUser($"owner-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Private note", "Content"), ct);

        SetUser($"another-user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Mediator.Send(new GetCommentsQuery(noteId), ct));
    }

    [Fact]
    public async Task GetComments_ShouldReturnEmptyList_WhenNoteHasNoComments()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var comments = await Mediator.Send(
            new GetCommentsQuery(noteId), ct);

        Assert.Empty(comments);
    }
}
