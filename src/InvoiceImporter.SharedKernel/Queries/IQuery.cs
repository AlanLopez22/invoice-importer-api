namespace InvoiceImporter.SharedKernel.Queries;

[SuppressMessage("Design", "CA1040:AvoidEmptyInterfaces", Justification = "Intentional marker interface used by the custom dispatcher.")]
public interface IQuery<out TResult>
{
}
