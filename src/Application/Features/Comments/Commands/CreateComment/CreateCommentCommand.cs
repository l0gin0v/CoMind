namespace CoMind.Application.Features.Comments.Commands.CreateComment;

public sealed record CreateCommentCommand(
    Guid NoteId,
    string Content) : IRequest<Guid>;
