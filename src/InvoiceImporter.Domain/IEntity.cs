namespace InvoiceImporter.Domain;

/// <summary>
/// Represents a model entity with an unique identifier of type <see cref="Guid" />.
/// </summary>
public interface IEntity
{
    Guid Id { get; init; }
    IReadOnlyCollection<BaseEvent> DomainEvents { get; }
}
