using System.Collections.Concurrent;
using System.Reflection;

namespace InvoiceImporter.SharedKernel.Dispatching;

public sealed class Dispatcher(IServiceProvider serviceProvider) : IDispatcher
{
    private static readonly ConcurrentDictionary<(Type RequestType, Type ResultType, Type OpenHandlerType), (Type ClosedHandlerType, MethodInfo HandleMethod)> HandlerCache = new();
    private static readonly ConcurrentDictionary<(Type RequestType, Type ResultType), (Type PipelineType, MethodInfo HandleMethod)> PipelineCache = new();

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Execute<TResponse>(command, typeof(ICommandHandler<,>), cancellationToken);
    }

    public Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return Execute<TResult>(query, typeof(IQueryHandler<,>), cancellationToken);
    }

    private async Task<TResult> Execute<TResult>(object request, Type openHandlerType, CancellationToken cancellationToken)
    {
        var requestType = request.GetType();
        var resultType = typeof(TResult);

        // Resolve handler type and method from cache
        var (closedHandlerType, handleMethod) = HandlerCache.GetOrAdd(
            (requestType, resultType, openHandlerType),
            static key =>
            {
                var closedType = key.OpenHandlerType.MakeGenericType(key.RequestType, key.ResultType);
                var method = closedType.GetMethod("Handle")
                    ?? throw new InvalidOperationException($"Handler {closedType.Name} does not implement a Handle method.");
                return (closedType, method);
            });

        var handler = serviceProvider.GetRequiredService(closedHandlerType);

        // Build the innermost delegate (actual handler invocation)
        Func<Task<TResult>> next = () =>
            (Task<TResult>)handleMethod.Invoke(handler, [request, cancellationToken])!;

        // Resolve pipeline behavior type and method from cache
        var (pipelineType, pipelineHandleMethod) = PipelineCache.GetOrAdd(
            (requestType, resultType),
            static key =>
            {
                var type = typeof(IPipelineBehavior<,>).MakeGenericType(key.RequestType, key.ResultType);
                var method = type.GetMethod("Handle")
                    ?? throw new InvalidOperationException("Pipeline behavior does not implement a Handle method.");
                return (type, method);
            });

        var behaviors = serviceProvider.GetServices(pipelineType).ToList();

        // Wrap behaviors in reverse so the first-registered runs outermost
        for (var i = behaviors.Count - 1; i >= 0; i--)
        {
            var behavior = behaviors[i];
            var currentNext = next;

            next = () =>
                (Task<TResult>)pipelineHandleMethod.Invoke(behavior, [request, currentNext, cancellationToken])!;
        }

        return await next();
    }
}
