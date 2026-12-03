using MediatR;

namespace CoMind.Application.Features.Notes.Queries.GetNotes;

public sealed record GetNotesQuery : IRequest<IReadOnlyList<NoteDto>>;
