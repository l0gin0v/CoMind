namespace CoMind.Application.Features.Tags.Commands.UpdateTag;

public sealed class UpdateTagCommandValidator
    : AbstractValidator<UpdateTagCommand>
{
    public UpdateTagCommandValidator()
    {
        RuleFor(x => x.TagId)
            .NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(50);
    }
}
