namespace CoMind.Application.Features.Notes.Commands.RestoreNote;

public sealed class RestoreNoteCommandHandler(
    INoteRepository noteRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<RestoreNoteCommand>
{
    public async Task Handle(
        RestoreNoteCommand request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var note = await noteRepository.GetByIdAsync(
            request.NoteId,
            cancellationToken);

        if (note is null)
            throw new NotFoundException(request.NoteId.ToString(), "Заметка");

        note.Restore(userId);

        noteRepository.Update(note);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
