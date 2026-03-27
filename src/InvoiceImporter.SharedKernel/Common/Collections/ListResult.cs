namespace InvoiceImporter.SharedKernel.Common.Collections;

public class ListResult<T>
{
    public IReadOnlyList<T> Items { get; }

    public ListResult(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        Items = items as List<T> ?? items.ToList();
    }
}

public static class ListResult
{
    public static ListResult<T> From<T>(IEnumerable<T> items)
    {
        return new ListResult<T>(items);
    }
}
