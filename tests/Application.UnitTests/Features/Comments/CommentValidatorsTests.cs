using CoMind.Application.Features.Comments.Commands.CreateComment;
using CoMind.Application.Features.Comments.Commands.DeleteComment;
using CoMind.Application.Features.Comments.Commands.RestoreComment;
using CoMind.Application.Features.Comments.Commands.UpdateComment;
using CoMind.Application.Features.Comments.Queries.GetArchivedComments;
using CoMind.Application.Features.Comments.Queries.GetComments;
using Xunit;

namespace CoMind.Application.UnitTests.Features.Comments;

public class CommentsValidatorsTests
{
    [Fact]
    public void CreateCommentValidator_ShouldAcceptValidCommand()
    {
        var validator = new CreateCommentCommandValidator();

        var result = validator.Validate(
            new CreateCommentCommand(Guid.NewGuid(), "Комментарий"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateCommentValidator_ShouldRejectEmptyNoteId()
    {
        var validator = new CreateCommentCommandValidator();

        var result = validator.Validate(
            new CreateCommentCommand(Guid.Empty, "Комментарий"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "NoteId");
    }

    [Fact]
    public void CreateCommentValidator_ShouldRejectEmptyContent()
    {
        var validator = new CreateCommentCommandValidator();

        var result = validator.Validate(
            new CreateCommentCommand(Guid.NewGuid(), ""));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Content");
    }

    [Fact]
    public void CreateCommentValidator_ShouldRejectContentLongerThan2000Characters()
    {
        var validator = new CreateCommentCommandValidator();

        var result = validator.Validate(
            new CreateCommentCommand(Guid.NewGuid(), new string('a', 2001)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Content");
    }

    [Fact]
    public void DeleteCommentValidator_ShouldAcceptValidCommand()
    {
        var validator = new DeleteCommentCommandValidator();

        var result = validator.Validate(
            new DeleteCommentCommand(Guid.NewGuid()));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void DeleteCommentValidator_ShouldRejectEmptyCommentId()
    {
        var validator = new DeleteCommentCommandValidator();

        var result = validator.Validate(
            new DeleteCommentCommand(Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "CommentId");
    }

    [Fact]
    public void RestoreCommentValidator_ShouldAcceptValidCommand()
    {
        var validator = new RestoreCommentCommandValidator();

        var result = validator.Validate(
            new RestoreCommentCommand(Guid.NewGuid()));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void RestoreCommentValidator_ShouldRejectEmptyCommentId()
    {
        var validator = new RestoreCommentCommandValidator();

        var result = validator.Validate(
            new RestoreCommentCommand(Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "CommentId");
    }

    [Fact]
    public void UpdateCommentValidator_ShouldAcceptValidCommand()
    {
        var validator = new UpdateCommentCommandValidator();

        var result = validator.Validate(
            new UpdateCommentCommand(Guid.NewGuid(), "Обновлённый комментарий"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateCommentValidator_ShouldRejectEmptyCommentId()
    {
        var validator = new UpdateCommentCommandValidator();

        var result = validator.Validate(
            new UpdateCommentCommand(Guid.Empty, "Комментарий"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "CommentId");
    }

    [Fact]
    public void UpdateCommentValidator_ShouldRejectEmptyContent()
    {
        var validator = new UpdateCommentCommandValidator();

        var result = validator.Validate(
            new UpdateCommentCommand(Guid.NewGuid(), ""));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Content");
    }

    [Fact]
    public void UpdateCommentValidator_ShouldRejectContentLongerThan2000Characters()
    {
        var validator = new UpdateCommentCommandValidator();

        var result = validator.Validate(
            new UpdateCommentCommand(Guid.NewGuid(), new string('a', 2001)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Content");
    }

    [Fact]
    public void GetCommentsValidator_ShouldAcceptValidQuery()
    {
        var validator = new GetCommentsQueryValidator();

        var result = validator.Validate(
            new GetCommentsQuery(Guid.NewGuid()));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void GetCommentsValidator_ShouldRejectEmptyNoteId()
    {
        var validator = new GetCommentsQueryValidator();

        var result = validator.Validate(
            new GetCommentsQuery(Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "NoteId");
    }

    [Fact]
    public void GetArchivedCommentsValidator_ShouldAcceptValidQuery()
    {
        var validator = new GetArchivedCommentsQueryValidator();

        var result = validator.Validate(
            new GetArchivedCommentsQuery(Guid.NewGuid()));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void GetArchivedCommentsValidator_ShouldRejectEmptyNoteId()
    {
        var validator = new GetArchivedCommentsQueryValidator();

        var result = validator.Validate(
            new GetArchivedCommentsQuery(Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "NoteId");
    }
}
