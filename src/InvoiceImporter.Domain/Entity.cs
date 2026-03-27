namespace InvoiceImporter.Domain;

public abstract class Entity : IEntity
{
    private readonly List<BaseEvent> _domainEvents = [];

    protected Entity()
    {
        Id = Guid.NewGuid();
    }

    public Guid Id { get; init; }

    public IReadOnlyCollection<BaseEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void AddDomainEvent(BaseEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void RemoveDomainEvent(BaseEvent domainEvent)
    {
        _domainEvents.Remove(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}