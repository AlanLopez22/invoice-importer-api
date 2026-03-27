namespace InvoiceImporter.SharedKernel.Common.Collections;

public record ListQuery(string OrderBy, string Term);

public static class ListQueryExtensions
{
    public static ICollection<SortCriterion> GetSortCriteria(this ListQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return SortCriteriaHelper.GetSortCriteria(query.OrderBy);
    }
}
