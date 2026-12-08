namespace CoMind.Application.Features.Comments.Commands.RestoreComment;

public sealed class RestoreCommentCommandHandler(
    ICommentRepository commentRepository,
    INoteRepository noteRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<RestoreCommentCommand>
{
    public async Task Handle(
        RestoreCommentCommand request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var comment = await commentRepository.GetByIdAsync(
            request.CommentId,
            cancellationToken);

        if (comment is null)
            throw new NotFoundException(request.CommentId.ToString(), "Комментарий");

        var note = await noteRepository.GetByIdAsync(
            comment.NoteId,
            cancellationToken);

        if (note is null)
            throw new NotFoundException(comment.NoteId.ToString(), "Заметка");

        comment.Restore(userId, note);

        commentRepository.Update(comment);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
