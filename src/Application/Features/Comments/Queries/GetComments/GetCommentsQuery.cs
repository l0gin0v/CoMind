namespace CoMind.Application.Features.Comments.Queries.GetComments;

public sealed record GetCommentsQuery(Guid NoteId)
    : IRequest<IReadOnlyList<CommentDto>>;
