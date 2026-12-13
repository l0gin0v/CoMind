namespace CoMind.Application.Features.Notes.Commands.UpdateNote;

public sealed class UpdateNoteCommandHandler(
    INoteRepository noteRepository,
    ITagRepository tagRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<UpdateNoteCommand>
{
    public async Task Handle(
        UpdateNoteCommand request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var note = await noteRepository.GetByIdAsync(
            request.NoteId,
            cancellationToken);

        if (note is null)
            throw new NotFoundException(request.NoteId.ToString(), "Заметка");

        if (!string.Equals(
                note.UserId,
                userId.Trim(),
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException();
        }

        var newTitle = NoteTitle.Create(request.Title);
        var newContent = NoteContent.Create(request.Content);

        var titleChanged = note.Title != newTitle;
        var contentChanged = note.Content != newContent;
        var tagChanged = note.TagId != request.TagId;

        if (!titleChanged && !contentChanged && !tagChanged)
            return;
        
        Tag? newTag = null;

        if (tagChanged && request.TagId.HasValue)
        {
            newTag = await tagRepository.GetByIdAsync(
                request.TagId.Value,
                cancellationToken);

            if (newTag is null)
                throw new NotFoundException(request.TagId.Value.ToString(), "Тег");
            
            if (!string.Equals(
                    newTag.UserId,
                    userId.Trim(),
                    StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException();
            }

            if (newTag.IsDeleted)
                throw new InvalidOperationException("Нельзя назначить удалённый тег.");
        }

        if (titleChanged)
            note.UpdateTitle(request.Title);

        if (contentChanged)
            note.UpdateContent(request.Content);

        if (tagChanged)
        {
            if (newTag is null)
                note.RemoveTag();
            else
                note.AssignTag(newTag);
        }

        noteRepository.Update(note);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
