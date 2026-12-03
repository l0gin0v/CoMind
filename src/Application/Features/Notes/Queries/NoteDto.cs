namespace CoMind.Application.Features.Notes.Queries;

public sealed record NoteDto(
    Guid Id,
    string Title,
    string Content,
    Guid? TagId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
