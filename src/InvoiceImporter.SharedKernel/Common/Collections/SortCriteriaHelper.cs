namespace InvoiceImporter.SharedKernel.Common.Collections;

public static class SortCriteriaHelper
{
    private static readonly SortCriterion[] Empty = [];

    public static ICollection<SortCriterion> GetSortCriteria(string orderByExpression)
    {
        return string.IsNullOrEmpty(orderByExpression)
            ? Empty
            : GetSortCriteriaInternal(orderByExpression)
            .ToList();
    }

    private static IEnumerable<SortCriterion> GetSortCriteriaInternal(string orderBy)
    {
        orderBy = orderBy.Trim();
        foreach (var criterion in orderBy.Split([','], StringSplitOptions.RemoveEmptyEntries))
        {
            var direction = ListSortDirection.Ascending;
            var startIndex = 0;
            switch (criterion[0])
            {
                case '-':
                    direction = ListSortDirection.Descending;
                    startIndex = 1;
                    break;

                case '+':
                    startIndex = 1;
                    break;
            }

            if (criterion.Length > startIndex)
            {
                yield return new SortCriterion(criterion[startIndex..], direction);
            }
        }
    }
}