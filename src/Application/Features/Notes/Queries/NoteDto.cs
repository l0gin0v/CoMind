namespace CoMind.Application.Features.Notes.Queries;

public sealed record NoteDto(
    Guid Id,
    string Title,
    string Content,
    Guid? TagId,
    long SyncVersion,
    DateTimeOffset CreatedAt,
    string? CreatedBy,
    DateTimeOffset UpdatedAt,
    string? UpdatedBy,
    DateTimeOffset? DeletedAt,
    string? DeletedBy);
