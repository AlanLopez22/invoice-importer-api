namespace InvoiceImporter.SharedKernel.Extensions;

public static class QueryableExtensions
{
    private static readonly MethodInfo OrderByMethod = GetMethodInfo(nameof(Queryable.OrderBy), 2);

    private static readonly MethodInfo OrderByDescendingMethod = GetMethodInfo(nameof(Queryable.OrderByDescending), 2);

    private static readonly MethodInfo ThenByMethod = GetMethodInfo(nameof(Queryable.ThenBy), 2);

    private static readonly MethodInfo ThenByDescendingMethod = GetMethodInfo(nameof(Queryable.ThenByDescending), 2);

    private static readonly MethodInfo StringContainsMethod = typeof(string).GetMethod("Contains", [typeof(string)])!;

    private static MethodInfo GetMethodInfo(string name, int parameterLength)
    {
        return typeof(Queryable).GetMethods()
            .Single(method => method.Name == name && method.GetParameters().Length == parameterLength);
    }

    public static IQueryable<T> OrderBy<T>(this IQueryable<T> source, string propertyName, ListSortDirection direction)
    {
        ArgumentNullException.ThrowIfNull(source);
        return OrderBy(source, propertyName, direction, 0);
    }

    public static IQueryable<T> OrderBy<T>(this IQueryable<T> source, ICollection<SortCriterion> ordering)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(ordering);

        var count = 0;

        foreach (var sortCriterion in ordering)
        {
            var temp = OrderBy(source, sortCriterion.Name, sortCriterion.Direction, count);

            if (temp != null)
            {
                source = temp;
                count++;
            }
        }

        return source;
    }

    public static IQueryable<T> OrderByOrDefault<T, TProp>(this IQueryable<T> source, ICollection<SortCriterion>? ordering,
        Expression<Func<T, TProp>> sortExpression)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (ordering != null && ordering.Count != 0)
        {
            var temp = OrderBy(source, ordering);
            if (!ReferenceEquals(temp, source))
            {
                // If we didn't get the same reference back, it means at least one ordering was applied
                return temp;
            }
        }

        return source.OrderBy(sortExpression);
    }

    public static IQueryable<T> OrderByOrDefaultDescending<T, TProp>(this IQueryable<T> source, ICollection<SortCriterion>? ordering,
        Expression<Func<T, TProp>> sortExpression)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (ordering != null && ordering.Count != 0)
        {
            var temp = OrderBy(source, ordering);
            if (!ReferenceEquals(temp, source))
            {
                // If we didn't get the same reference back, it means at least one ordering was applied
                return temp;
            }
        }
        return source.OrderByDescending(sortExpression);
    }

    public static IQueryable<TEntity> WithTerm<TEntity>(this IQueryable<TEntity> source, Expression<Func<TEntity, string>> selector, string value)
    {
        var name = value?.Replace("*", string.Empty, StringComparison.Ordinal);

        if (!string.IsNullOrWhiteSpace(name))
        {
            ArgumentNullException.ThrowIfNull(selector);
            var comparer = GetComparer(selector, name);
            source = source.Where(comparer);
        }

        return source;
    }

    public static IQueryable<TEntity> Equals<TEntity, TValue>(this IQueryable<TEntity> source, Expression<Func<TEntity, TValue>> selector, TValue value)
    {
        if (value != null)
        {
            var parameter = selector.Parameters[0];
            var body = Expression.Equal(selector.Body, Expression.Constant(value, typeof(TValue)));
            var predicate = Expression.Lambda<Func<TEntity, bool>>(body, parameter);
            source = source.Where(predicate);
        }

        return source;
    }

    private static IQueryable<T> OrderBy<T>(IQueryable<T> source, string propertyName, ListSortDirection direction, int times)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            return source;
        }

        var properties = propertyName.Split(['.'], StringSplitOptions.RemoveEmptyEntries);
        var type = typeof(T);
        var arg = Expression.Parameter(type, "x");
        Expression expr = arg;

        foreach (var property in properties)
        {
            var propertyInfo = type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            if (propertyInfo == null)
            {
                // Invalid property name
                return source;
            }

            expr = Expression.Property(expr, propertyInfo);
            type = propertyInfo.PropertyType;
        }

        MethodInfo orderingMethod = (times == 0)
            ? (direction == ListSortDirection.Ascending ? OrderByMethod : OrderByDescendingMethod)
            : (direction == ListSortDirection.Ascending ? ThenByMethod : ThenByDescendingMethod);

        var delegateType = typeof(Func<,>).MakeGenericType(typeof(T), type);
        var lambda = Expression.Lambda(delegateType, expr, arg);
        var result = orderingMethod.MakeGenericMethod(typeof(T), type).Invoke(null, [source, lambda]);

        if (result is IOrderedQueryable<T> orderedQueryable)
        {
            return orderedQueryable;
        }

        // If result is not an IOrderedQueryable<T>, return the source without ordering
        return source;
    }

    private static Expression<Func<TEntity, bool>> GetComparer<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> selector, TProperty value)
    {
        return GetComparer(selector, value, StringContainsMethod);
    }

    private static Expression<Func<TEntity, bool>> GetComparer<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> selector, TProperty value, MethodInfo methodInfo)
    {
        var parameter = selector.Parameters[0];
        Expression body = Expression.Call(selector.Body, methodInfo, Expression.Constant(value));
        Expression<Func<TEntity, bool>> lambda = Expression.Lambda<Func<TEntity, bool>>(body, parameter);

        return lambda;
    }
}