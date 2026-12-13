namespace CoMind.Domain.Entities;

public class Tag : AuditableEntity, ISyncable
{
    public TagName Name { get; private set; } = default!;

    public Color? Color { get; private set; }

    public string UserId { get; private set; } = default!;

    private SyncVersion _syncVersion = SyncVersion.Initial();

    public SyncVersion SyncVersion => _syncVersion;

    private Tag() { }
    private Tag(Guid? id) : base(id) { }

    public static Tag Create(string userId, string name, Color? color = null, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("Необходимо указать пользователя.");

        var tag = new Tag(id)
        {
            UserId = userId.Trim(),
            Name = TagName.Create(name),
            Color = color
        };

        tag.AddDomainEvent(
            new TagCreatedEvent(tag.Id, tag.Name.Value, tag.UserId));

        return tag;
    }
    
    public void Update(string name, Color? color)
    {
        EnsureNotDeleted();

        var newName = TagName.Create(name);

        if (Name == newName && Equals(Color, color))
            throw new DomainException("Новые значения должны отличаться от текущих.");

        Name = newName;
        Color = color;
    }

    public void Rename(string name)
    {
        EnsureNotDeleted();

        var newName = TagName.Create(name);

        if (Name == newName)
            throw new DomainException("Новое название должно отличаться от текущего.");

        Name = newName;
    }

    public void ChangeColor(Color? color)
    {
        EnsureNotDeleted();

        if (Equals(Color, color))
            throw new DomainException("Новый цвет должен отличаться от текущего.");

        Color = color;
    }

    public void Delete(string deletedBy)
    {
        if (IsDeleted)
            throw new DomainException("Тег уже удалён.");

        if (string.IsNullOrWhiteSpace(deletedBy))
            throw new DomainException("Необходимо указать пользователя.");

        deletedBy = deletedBy.Trim();

        if (!string.Equals(deletedBy, UserId, StringComparison.Ordinal))
            throw new DomainException("Удалить тег может только его владелец.");

        DeletedAt = DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }

    public void Restore(string restoredBy)
    {
        if (!IsDeleted)
            throw new DomainException("Тег не удалён.");

        if (string.IsNullOrWhiteSpace(restoredBy))
            throw new DomainException("Необходимо указать пользователя.");

        restoredBy = restoredBy.Trim();

        if (!string.Equals(restoredBy, UserId, StringComparison.Ordinal))
            throw new DomainException("Восстановить тег может только его владелец.");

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

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
            throw new DomainException("Нельзя изменять удалённый тег.");
    }
}
