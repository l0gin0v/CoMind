namespace CoMind.Application.Features.Notes.Commands.UpdateNote;

public sealed record UpdateNoteCommand(
    Guid NoteId,
    string Title,
    string Content,
    Guid? TagId) : IRequest;
