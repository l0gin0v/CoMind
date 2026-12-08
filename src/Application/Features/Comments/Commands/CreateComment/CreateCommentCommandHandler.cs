namespace CoMind.Application.Features.Comments.Commands.CreateComment;

public sealed class CreateCommentCommandHandler(
    INoteRepository noteRepository,
    ICommentRepository commentRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<CreateCommentCommand, Guid>
{
    public async Task<Guid> Handle(
        CreateCommentCommand request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var note = await noteRepository.GetByIdAsync(
            request.NoteId,
            cancellationToken);

        if (note is null)
            throw new NotFoundException(request.NoteId.ToString(), "Заметка");
        
        if (!string.Equals(
                note.UserId,
                userId.Trim(),
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException();
        }

        var comment = Comment.Create(
            note,
            userId.Trim(),
            request.Content);

        await commentRepository.AddAsync(comment, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return comment.Id;
    }
}
