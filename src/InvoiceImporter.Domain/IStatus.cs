namespace InvoiceImporter.Domain;
public interface IStatus<T>
{
    T Status { get; set; }
}