namespace InvoiceImporter.SharedKernel.Dispatching;

public interface IDomainEventDispatcher
{
    Task Dispatch(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
