namespace CoMind.Application.Features.Notes.Commands.RestoreNote;

public sealed class RestoreNoteCommandValidator
    : AbstractValidator<RestoreNoteCommand>
{
    public RestoreNoteCommandValidator()
    {
        RuleFor(x => x.NoteId)
            .NotEmpty();
    }
}
