namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record CommentSnapshotDto(
    string Content,
    Guid NoteId,
    string AuthorId,
    bool IsDeleted,
    DateTimeOffset CreatedAt,
    string? CreatedBy,
    DateTimeOffset UpdatedAt,
    string? UpdatedBy,
    DateTimeOffset? DeletedAt,
    string? DeletedBy);
