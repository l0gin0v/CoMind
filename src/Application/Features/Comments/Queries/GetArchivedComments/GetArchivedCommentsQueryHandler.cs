namespace CoMind.Application.Features.Comments.Queries.GetArchivedComments;

public sealed class GetArchivedCommentsQueryHandler(
    INoteRepository noteRepository,
    ICommentRepository commentRepository,
    IUser user)
    : IRequestHandler<GetArchivedCommentsQuery, IReadOnlyList<CommentDto>>
{
    public async Task<IReadOnlyList<CommentDto>> Handle(
        GetArchivedCommentsQuery request,
        CancellationToken cancellationToken)
    {
        var note = await noteRepository.GetByIdAsync(
            request.NoteId,
            cancellationToken);

        if (note is null)
            throw new NotFoundException(request.NoteId.ToString(), "Заметка");

        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        if (!string.Equals(
                note.UserId,
                userId.Trim(),
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException();
        }
        
        var comments = await commentRepository.GetByNoteIdAsync(
            request.NoteId,
            cancellationToken);

        return comments
            .Where(comment => comment.IsDeleted)
            .Select(comment => new CommentDto(
                comment.Id,
                comment.NoteId,
                comment.Content,
                comment.AuthorId,
                comment.CreatedAt,
                comment.UpdatedAt))
            .ToList();
    }
}
