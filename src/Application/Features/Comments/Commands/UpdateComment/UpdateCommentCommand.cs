namespace CoMind.Application.Features.Comments.Commands.UpdateComment;

public sealed record UpdateCommentCommand(
    Guid CommentId,
    string Content) : IRequest;
