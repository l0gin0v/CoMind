namespace CoMind.Application.Features.Tags.Commands.CreateTag;

public sealed class CreateTagCommandValidator
    : AbstractValidator<CreateTagCommand>
{
    public CreateTagCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.Color)
            .NotEmpty();
    }
}
