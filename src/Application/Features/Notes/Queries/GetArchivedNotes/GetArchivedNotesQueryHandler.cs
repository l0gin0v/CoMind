namespace CoMind.Application.Features.Notes.Queries.GetArchivedNotes;

public sealed class GetArchivedNotesQueryHandler(
    INoteRepository noteRepository,
    IUser user)
    : IRequestHandler<GetArchivedNotesQuery, IReadOnlyList<NoteDto>>
{
    public async Task<IReadOnlyList<NoteDto>> Handle(
        GetArchivedNotesQuery request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var notes = await noteRepository.GetByUserIdAsync(
            userId,
            cancellationToken);

        return notes
            .Where(note => note.IsDeleted)
            .Select(note => new NoteDto(
                note.Id,
                note.Title.Value,
                note.Content.Markdown,
                note.TagId,
                note.SyncVersion.Value,
                note.CreatedAt,
                note.CreatedBy,
                note.UpdatedAt,
                note.UpdatedBy,
                note.DeletedAt,
                note.DeletedBy))
            .ToList();
    }
}
