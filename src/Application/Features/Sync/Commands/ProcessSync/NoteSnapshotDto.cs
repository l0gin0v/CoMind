namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record NoteSnapshotDto(
    string Title,
    string Content,
    Guid? TagId,
    bool IsDeleted,
    DateTimeOffset CreatedAt,
    string? CreatedBy,
    DateTimeOffset UpdatedAt,
    string? UpdatedBy,
    DateTimeOffset? DeletedAt,
    string? DeletedBy);
