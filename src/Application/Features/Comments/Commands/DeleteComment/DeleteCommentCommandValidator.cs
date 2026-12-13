namespace CoMind.Application.Features.Comments.Commands.DeleteComment;

public sealed class DeleteCommentCommandValidator
    : AbstractValidator<DeleteCommentCommand>
{
    public DeleteCommentCommandValidator()
    {
        RuleFor(x => x.CommentId)
            .NotEmpty();
    }
}
