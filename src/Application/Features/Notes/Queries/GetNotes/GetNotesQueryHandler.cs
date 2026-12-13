namespace CoMind.Application.Features.Notes.Queries.GetNotes;

public sealed class GetNotesQueryHandler(
    INoteRepository noteRepository,
    IUser user)
    : IRequestHandler<GetNotesQuery, IReadOnlyList<NoteDto>>
{
    public async Task<IReadOnlyList<NoteDto>> Handle(
        GetNotesQuery request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var notes = await noteRepository.GetByUserIdAsync(
            userId,
            cancellationToken);

        return notes
            .Where(note => !note.IsDeleted)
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
