namespace CoMind.Application.Features.Comments.Commands.RestoreComment;

public sealed record RestoreCommentCommand(Guid CommentId) : IRequest;
