namespace CoMind.Application.Features.Notes.Queries.GetArchivedNotes;

public sealed record GetArchivedNotesQuery
    : IRequest<IReadOnlyList<NoteDto>>;
