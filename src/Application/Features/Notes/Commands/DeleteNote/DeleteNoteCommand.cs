namespace CoMind.Application.Features.Notes.Commands.DeleteNote;

public sealed record DeleteNoteCommand(Guid NoteId) : IRequest;
