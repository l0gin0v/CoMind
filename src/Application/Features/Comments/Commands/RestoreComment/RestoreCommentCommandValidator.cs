namespace CoMind.Application.Features.Comments.Commands.RestoreComment;

public sealed class RestoreCommentCommandValidator
    : AbstractValidator<RestoreCommentCommand>
{
    public RestoreCommentCommandValidator()
    {
        RuleFor(x => x.CommentId)
            .NotEmpty();
    }
}
