namespace CoMind.Application.Features.Comments.Queries.GetArchivedComments;

public sealed record GetArchivedCommentsQuery(Guid NoteId)
    : IRequest<IReadOnlyList<CommentDto>>;
