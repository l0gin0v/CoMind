namespace CoMind.Application.Features.Notes.Commands.UpdateNote;

public sealed class UpdateNoteCommandValidator
    : AbstractValidator<UpdateNoteCommand>
{
    public UpdateNoteCommandValidator()
    {
        RuleFor(x => x.NoteId)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Content)
            .NotNull();
    }
}
