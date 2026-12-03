namespace CoMind.Application.Features.Tags.Commands.RestoreTag;

public sealed class RestoreTagCommandValidator
    : AbstractValidator<RestoreTagCommand>
{
    public RestoreTagCommandValidator()
    {
        RuleFor(x => x.TagId)
            .NotEmpty();
    }
}
