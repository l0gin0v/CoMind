using System.ComponentModel.DataAnnotations.Schema;

namespace CoMind.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; private set; }

    protected Entity(Guid? id = null)
    {
        if (id == Guid.Empty)
            throw new DomainException("Идентификатор сущности не может быть пустым.");

        Id = id ?? Guid.NewGuid();
    }

    private readonly List<Event> _domainEvents = [];

    [NotMapped]
    public IReadOnlyCollection<Event> DomainEvents => _domainEvents.AsReadOnly();

    public void AddDomainEvent(Event domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    public void RemoveDomainEvent(Event domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Remove(domainEvent);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
