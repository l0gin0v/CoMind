namespace CoMind.Domain.Entities;

public class Comment : AuditableEntity, ISyncable
{
    public string Content { get; private set; } = default!;

    public Guid NoteId { get; private set; }

    public Note Note { get; private set; } = default!;

    public string AuthorId { get; private set; } = default!;

    private SyncVersion _syncVersion = SyncVersion.Initial();

    public SyncVersion SyncVersion => _syncVersion;

    private Comment() { }
    private Comment(Guid? id) : base(id) { }

    public static Comment Create(Note note, string authorId, string content, Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(note);

        if (note.IsDeleted)
            throw new DomainException("Нельзя создавать комментарии к удалённой заметке.");

        if (string.IsNullOrWhiteSpace(authorId))
            throw new DomainException("Необходимо указать автора комментария.");

        if (string.IsNullOrWhiteSpace(content))
            throw new DomainException("Комментарий не может быть пустым.");

        authorId = authorId.Trim();
        content = content.Trim();

        if (content.Length > 2000)
            throw new DomainException("Комментарий не может превышать 2000 символов.");

        var comment = new Comment(id)
        {
            NoteId = note.Id,
            Note = note,
            AuthorId = authorId,
            Content = content,
        };

        comment.AddDomainEvent(
            new CommentCreatedEvent(comment.Id, comment.NoteId, comment.AuthorId));

        return comment;
    }

    public void UpdateContent(string newContent, string userId, Note note)
    {
        ArgumentNullException.ThrowIfNull(note);
        
        if (IsDeleted)
            throw new DomainException("Нельзя изменять удалённый комментарий.");

        EnsureCorrectNote(note);

        if (note.IsDeleted)
            throw new DomainException("Нельзя изменять комментарий удалённой заметки.");

        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("Необходимо указать пользователя.");

        userId = userId.Trim();

        if (!string.Equals(AuthorId, userId, StringComparison.Ordinal))
            throw new DomainException("Редактировать комментарий может только его автор.");

        if (string.IsNullOrWhiteSpace(newContent))
            throw new DomainException("Комментарий не может быть пустым.");

        newContent = newContent.Trim();

        if (newContent.Length > 2000)
            throw new DomainException("Комментарий не может превышать 2000 символов.");

        if (Content == newContent)
            throw new DomainException("Новое содержимое должно отличаться от прошлого.");

        Content = newContent;
    }

    public void Delete(string deletedBy, Note note)
    {
        if (IsDeleted)
            throw new DomainException("Комментарий уже удалён.");

        ArgumentNullException.ThrowIfNull(note);

        EnsureCorrectNote(note);

        if (note.IsDeleted)
            throw new DomainException("Нельзя удалять комментарий к удалённой заметке.");

        if (string.IsNullOrWhiteSpace(deletedBy))
            throw new DomainException("Необходимо указать пользователя.");

        deletedBy = deletedBy.Trim();

        if (!string.Equals(AuthorId, deletedBy, StringComparison.Ordinal))
            throw new DomainException("Удалить комментарий может только его автор.");

        DeletedAt = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    public void Restore(string restoredBy, Note note)
    {
        if (!IsDeleted)
            throw new DomainException("Комментарий не удалён.");

        ArgumentNullException.ThrowIfNull(note);

        EnsureCorrectNote(note);

        if (note.IsDeleted)
            throw new DomainException("Нельзя восстанавливать комментарий к удалённой заметке.");

        if (string.IsNullOrWhiteSpace(restoredBy))
            throw new DomainException("Необходимо указать пользователя.");

        restoredBy = restoredBy.Trim();

        if (!string.Equals(AuthorId, restoredBy, StringComparison.Ordinal))
            throw new DomainException("Восстановить комментарий может только его автор.");

        DeletedAt = null;
        DeletedBy = null;
    }
    
    public void ApplyServerVersion(SyncVersion newVersion)
    {
        ArgumentNullException.ThrowIfNull(newVersion);

        if (_syncVersion.Value == long.MaxValue)
            throw new DomainException("Достигнуто максимальное значение версии синхронизации.");

        if (newVersion.Value != _syncVersion.Value + 1)
            throw new DomainException("Новая версия синхронизации должна увеличиваться ровно на единицу.");

        _syncVersion = newVersion;
    }

    private void EnsureCorrectNote(Note note)
    {
        if (note.Id != NoteId)
            throw new DomainException("Указана другая заметка.");
    }
}
