namespace CoMind.Application.Features.Notes.Commands.RestoreNote;

public sealed record RestoreNoteCommand(Guid NoteId) : IRequest;
