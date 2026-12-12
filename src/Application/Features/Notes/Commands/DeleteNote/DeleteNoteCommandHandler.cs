namespace CoMind.Application.Features.Notes.Commands.DeleteNote;

public sealed class DeleteNoteCommandHandler(
    INoteRepository noteRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<DeleteNoteCommand>
{
    public async Task Handle(
        DeleteNoteCommand request,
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

        note.Delete(userId);

        noteRepository.Update(note);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
