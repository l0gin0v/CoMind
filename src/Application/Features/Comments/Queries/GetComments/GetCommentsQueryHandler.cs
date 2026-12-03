namespace CoMind.Application.Features.Comments.Queries.GetComments;

public sealed class GetCommentsQueryHandler(
    INoteRepository noteRepository,
    ICommentRepository commentRepository)
    : IRequestHandler<GetCommentsQuery, IReadOnlyList<CommentDto>>
{
    public async Task<IReadOnlyList<CommentDto>> Handle(
        GetCommentsQuery request,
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
            .Where(comment => !comment.IsDeleted)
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
