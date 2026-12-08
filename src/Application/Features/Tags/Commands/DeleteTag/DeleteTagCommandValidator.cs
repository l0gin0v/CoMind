namespace CoMind.Application.Features.Tags.Commands.DeleteTag;

public sealed class DeleteTagCommandValidator
    : AbstractValidator<DeleteTagCommand>
{
    public DeleteTagCommandValidator()
    {
        RuleFor(x => x.TagId)
            .NotEmpty();
    }
}
