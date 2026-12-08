namespace CoMind.Application.Features.Notes.Commands.DeleteNote;

public sealed class DeleteNoteCommandValidator
    : AbstractValidator<DeleteNoteCommand>
{
    public DeleteNoteCommandValidator()
    {
        RuleFor(x => x.NoteId)
            .NotEmpty();
    }
}
