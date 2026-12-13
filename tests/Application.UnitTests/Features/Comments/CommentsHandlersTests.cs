using Ardalis.GuardClauses;
using CoMind.Application.Common.Interfaces;
using CoMind.Application.Features.Comments.Commands.CreateComment;
using CoMind.Application.Features.Comments.Commands.DeleteComment;
using CoMind.Application.Features.Comments.Commands.RestoreComment;
using CoMind.Application.Features.Comments.Commands.UpdateComment;
using CoMind.Application.Features.Comments.Queries.GetArchivedComments;
using CoMind.Application.Features.Comments.Queries.GetComments;
using CoMind.Domain.Entities;
using CoMind.Domain.Exceptions;
using Moq;
using Shouldly;
using Xunit;

namespace CoMind.Application.UnitTests.Features.Comments;

public class CommentsHandlersTests
{
    private const string UserId = "user-1";
    private const string OtherUserId = "user-2";

    private readonly Mock<INoteRepository> _noteRepository = new();
    private readonly Mock<ICommentRepository> _commentRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUser> _user = new();

    public CommentsHandlersTests()
    {
        _user.Setup(x => x.Id).Returns(UserId);
        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    private Note CreateNote(string userId = UserId)
        => Note.Create(userId, "Заголовок", "Содержимое");

    private Comment CreateComment(
        Note note,
        string authorId = UserId,
        string content = "Комментарий")
        => Comment.Create(note, authorId, content);

    [Fact]
    public async Task CreateComment_ShouldCreateAndSaveComment()
    {
        var note = CreateNote();

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _commentRepository
            .Setup(x => x.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new CreateCommentCommandHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        var result = await handler.Handle(
            new CreateCommentCommand(note.Id, "Новый комментарий"),
            CancellationToken.None);

        result.ShouldNotBe(Guid.Empty);

        _commentRepository.Verify(
            x => x.AddAsync(
                It.Is<Comment>(comment =>
                    comment.Id == result &&
                    comment.NoteId == note.Id &&
                    comment.AuthorId == UserId &&
                    comment.Content == "Новый комментарий"),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateComment_ShouldTrimUserIdBeforeCreatingComment()
    {
        var note = CreateNote();
        _user.Setup(x => x.Id).Returns($" {UserId} ");

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        Comment? addedComment = null;

        _commentRepository
            .Setup(x => x.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
            .Callback<Comment, CancellationToken>((comment, _) => addedComment = comment)
            .Returns(Task.CompletedTask);

        var handler = new CreateCommentCommandHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new CreateCommentCommand(note.Id, "Комментарий"),
            CancellationToken.None);

        addedComment.ShouldNotBeNull();
        addedComment.AuthorId.ShouldBe(UserId);
    }

    [Fact]
    public async Task CreateComment_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        _user.Setup(x => x.Id).Returns((string?)null);

        var handler = new CreateCommentCommandHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new CreateCommentCommand(Guid.NewGuid(), "Комментарий"),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateComment_ShouldThrow_WhenNoteDoesNotExist()
    {
        _noteRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Note?)null);

        var handler = new CreateCommentCommandHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(
                new CreateCommentCommand(Guid.NewGuid(), "Комментарий"),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateComment_ShouldThrow_WhenNoteBelongsToAnotherUser()
    {
        var note = CreateNote(OtherUserId);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new CreateCommentCommandHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new CreateCommentCommand(note.Id, "Комментарий"),
                CancellationToken.None));

        _commentRepository.Verify(
            x => x.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateComment_ShouldThrow_WhenNoteIsDeleted()
    {
        var note = CreateNote();
        note.Delete(UserId);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new CreateCommentCommandHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<DomainException>(
            () => handler.Handle(
                new CreateCommentCommand(note.Id, "Комментарий"),
                CancellationToken.None));
    }

    [Fact]
    public async Task GetComments_ShouldReturnOnlyActiveComments()
    {
        var note = CreateNote();
        var activeComment = CreateComment(note, content: "Активный");
        var deletedComment = CreateComment(note, content: "Удалённый");
        deletedComment.Delete(UserId, note);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _commentRepository
            .Setup(x => x.GetByNoteIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([activeComment, deletedComment]);

        var handler = new GetCommentsQueryHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _user.Object);

        var result = await handler.Handle(
            new GetCommentsQuery(note.Id),
            CancellationToken.None);

        result.Count.ShouldBe(1);
        result[0].Id.ShouldBe(activeComment.Id);
        result[0].Content.ShouldBe("Активный");
    }

    [Fact]
    public async Task GetComments_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        var note = CreateNote();
        _user.Setup(x => x.Id).Returns((string?)null);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new GetCommentsQueryHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(new GetCommentsQuery(note.Id), CancellationToken.None));
    }

    [Fact]
    public async Task GetComments_ShouldThrow_WhenNoteBelongsToAnotherUser()
    {
        var note = CreateNote(OtherUserId);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new GetCommentsQueryHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(new GetCommentsQuery(note.Id), CancellationToken.None));

        _commentRepository.Verify(
            x => x.GetByNoteIdAsync(note.Id, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetArchivedComments_ShouldReturnOnlyDeletedComments()
    {
        var note = CreateNote();
        var activeComment = CreateComment(note, content: "Активный");
        var deletedComment = CreateComment(note, content: "Удалённый");
        deletedComment.Delete(UserId, note);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _commentRepository
            .Setup(x => x.GetByNoteIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([activeComment, deletedComment]);

        var handler = new GetArchivedCommentsQueryHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _user.Object);

        var result = await handler.Handle(
            new GetArchivedCommentsQuery(note.Id),
            CancellationToken.None);

        result.Count.ShouldBe(1);
        result[0].Id.ShouldBe(deletedComment.Id);
        result[0].Content.ShouldBe("Удалённый");
    }

    [Fact]
    public async Task GetArchivedComments_ShouldThrow_WhenNoteBelongsToAnotherUser()
    {
        var note = CreateNote(OtherUserId);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new GetArchivedCommentsQueryHandler(
            _noteRepository.Object,
            _commentRepository.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new GetArchivedCommentsQuery(note.Id),
                CancellationToken.None));

        _commentRepository.Verify(
            x => x.GetByNoteIdAsync(note.Id, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateComment_ShouldUpdateAndSaveComment()
    {
        var note = CreateNote();
        var comment = CreateComment(note);

        _commentRepository
            .Setup(x => x.GetByIdAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new UpdateCommentCommandHandler(
            _commentRepository.Object,
            _noteRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new UpdateCommentCommand(comment.Id, "Обновлённый комментарий"),
            CancellationToken.None);

        comment.Content.ShouldBe("Обновлённый комментарий");

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateComment_ShouldThrow_WhenUserIsNotAuthor()
    {
        var note = CreateNote();
        var comment = CreateComment(note, OtherUserId);

        _commentRepository
            .Setup(x => x.GetByIdAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new UpdateCommentCommandHandler(
            _commentRepository.Object,
            _noteRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<DomainException>(
            () => handler.Handle(
                new UpdateCommentCommand(comment.Id, "Новый текст"),
                CancellationToken.None));
    }

    [Fact]
    public async Task UpdateComment_ShouldThrow_WhenParentNoteIsDeleted()
    {
        var note = CreateNote();
        var comment = CreateComment(note);
        note.Delete(UserId);

        _commentRepository
            .Setup(x => x.GetByIdAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new UpdateCommentCommandHandler(
            _commentRepository.Object,
            _noteRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<DomainException>(
            () => handler.Handle(
                new UpdateCommentCommand(comment.Id, "Новый текст"),
                CancellationToken.None));
    }

    [Fact]
    public async Task DeleteComment_ShouldDeleteAndSaveComment()
    {
        var note = CreateNote();
        var comment = CreateComment(note);

        _commentRepository
            .Setup(x => x.GetByIdAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new DeleteCommentCommandHandler(
            _commentRepository.Object,
            _noteRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new DeleteCommentCommand(comment.Id),
            CancellationToken.None);

        comment.IsDeleted.ShouldBeTrue();

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteComment_ShouldThrow_WhenUserIsNotAuthor()
    {
        var note = CreateNote();
        var comment = CreateComment(note, OtherUserId);

        _commentRepository
            .Setup(x => x.GetByIdAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new DeleteCommentCommandHandler(
            _commentRepository.Object,
            _noteRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<DomainException>(
            () => handler.Handle(
                new DeleteCommentCommand(comment.Id),
                CancellationToken.None));
    }

    [Fact]
    public async Task RestoreComment_ShouldRestoreAndSaveComment()
    {
        var note = CreateNote();
        var comment = CreateComment(note);
        comment.Delete(UserId, note);

        _commentRepository
            .Setup(x => x.GetByIdAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new RestoreCommentCommandHandler(
            _commentRepository.Object,
            _noteRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new RestoreCommentCommand(comment.Id),
            CancellationToken.None);

        comment.IsDeleted.ShouldBeFalse();

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RestoreComment_ShouldThrow_WhenUserIsNotAuthor()
    {
        var note = CreateNote();
        var comment = CreateComment(note, OtherUserId);
        comment.Delete(OtherUserId, note);

        _commentRepository
            .Setup(x => x.GetByIdAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _noteRepository
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new RestoreCommentCommandHandler(
            _commentRepository.Object,
            _noteRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<DomainException>(
            () => handler.Handle(
                new RestoreCommentCommand(comment.Id),
                CancellationToken.None));
    }
}
