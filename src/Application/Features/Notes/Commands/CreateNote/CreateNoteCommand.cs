using MediatR;

namespace CoMind.Application.Features.Notes.Commands.CreateNote;

public sealed record CreateNoteCommand(
    string Title,
    string Content) : IRequest<Guid>;
