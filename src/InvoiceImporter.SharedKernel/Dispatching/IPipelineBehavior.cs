namespace InvoiceImporter.SharedKernel.Dispatching;

public interface IPipelineBehavior<TRequest, TResponse>
{
    Task<TResponse> Handle(TRequest request, Func<Task<TResponse>> continuation, CancellationToken cancellationToken);
}
