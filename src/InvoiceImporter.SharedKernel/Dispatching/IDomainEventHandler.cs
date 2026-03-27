namespace InvoiceImporter.SharedKernel.Dispatching;

[SuppressMessage("Naming", "CA1711:IdentifiersShouldNotHaveIncorrectSuffix", Justification = "'EventHandler' suffix is intentional for domain event handlers.")]
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken = default);
}
