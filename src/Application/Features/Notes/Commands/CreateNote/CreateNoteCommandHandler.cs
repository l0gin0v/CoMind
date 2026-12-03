namespace CoMind.Application.Features.Notes.Commands.CreateNote;

public sealed class CreateNoteCommandHandler(
    INoteRepository noteRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<CreateNoteCommand, Guid>
{
    public async Task<Guid> Handle(
        CreateNoteCommand request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var note = Note.Create(
            userId,
            request.Title,
            request.Content);

        await noteRepository.AddAsync(note, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return note.Id;
    }
}
