using System.Collections.Concurrent;
using System.Reflection;

namespace InvoiceImporter.SharedKernel.Dispatching;

public sealed class DomainEventDispatcher(IServiceProvider serviceProvider) : IDomainEventDispatcher
{
    private static readonly ConcurrentDictionary<Type, (Type HandlerType, MethodInfo HandleMethod)> HandlerCache = new();

    public async Task Dispatch(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var eventType = domainEvent.GetType();

        var (handlerType, handleMethod) = HandlerCache.GetOrAdd(
            eventType,
            static key =>
            {
                var type = typeof(IDomainEventHandler<>).MakeGenericType(key);
                var method = type.GetMethod("Handle")
                    ?? throw new InvalidOperationException($"Domain event handler for {key.Name} does not implement a Handle method.");
                return (type, method);
            });

        var handlers = serviceProvider.GetServices(handlerType);

        foreach (var handler in handlers)
        {
            await (Task)handleMethod.Invoke(handler, [domainEvent, cancellationToken])!;
        }
    }
}
