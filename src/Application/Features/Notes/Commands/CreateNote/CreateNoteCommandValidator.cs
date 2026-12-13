namespace CoMind.Application.Features.Notes.Commands.CreateNote;

public sealed class CreateNoteCommandValidator
    : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Content)
            .NotNull();
    }
}
