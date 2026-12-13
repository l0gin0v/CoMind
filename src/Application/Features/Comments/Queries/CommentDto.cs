namespace CoMind.Application.Features.Comments.Queries;

public sealed record CommentDto(
    Guid Id,
    Guid NoteId,
    string Content,
    string AuthorId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
