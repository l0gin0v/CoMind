namespace CoMind.Application.Features.Comments.Commands.UpdateComment;

public sealed class UpdateCommentCommandHandler(
    ICommentRepository commentRepository,
    INoteRepository noteRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<UpdateCommentCommand>
{
    public async Task Handle(
        UpdateCommentCommand request,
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

        comment.UpdateContent(
            request.Content,
            userId,
            note);

        commentRepository.Update(comment);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
