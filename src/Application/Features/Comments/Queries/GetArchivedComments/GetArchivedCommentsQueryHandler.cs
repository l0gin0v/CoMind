namespace CoMind.Application.Features.Comments.Queries.GetArchivedComments;

public sealed class GetArchivedCommentsQueryHandler(
    INoteRepository noteRepository,
    ICommentRepository commentRepository)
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
            throw new KeyNotFoundException("Заметка не найдена.");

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
