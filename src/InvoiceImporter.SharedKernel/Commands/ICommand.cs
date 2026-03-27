namespace InvoiceImporter.SharedKernel.Commands;

[SuppressMessage("Design", "CA1040:AvoidEmptyInterfaces", Justification = "Intentional marker interface used by the custom dispatcher.")]
public interface ICommand<out TResponse>
{
}
