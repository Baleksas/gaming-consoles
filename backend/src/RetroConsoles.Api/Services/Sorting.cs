using System.Linq.Expressions;
using RetroConsoles.Api.Contracts;
using RetroConsoles.Api.Errors;

namespace RetroConsoles.Api.Services;

// Applies a whitelisted sort from a ListQuery; unknown keys become field-keyed 400s.
public static class Sorting
{
    public const string DefaultSort = "name";

    public delegate IOrderedQueryable<T> SortColumn<T>(IQueryable<T> source, bool descending);

    public static SortColumn<T> By<T, TKey>(Expression<Func<T, TKey>> key) =>
        (source, descending) => descending ? source.OrderByDescending(key) : source.OrderBy(key);

    public static IOrderedQueryable<T> ApplySort<T>(
        this IQueryable<T> source,
        ListQuery query,
        IReadOnlyDictionary<string, SortColumn<T>> columns)
    {
        var sort = query.Sort ?? DefaultSort;
        if (!columns.TryGetValue(sort, out var column))
        {
            throw new DomainValidationException(
                nameof(ListQuery.Sort),
                $"Unknown sort column '{sort}'. Allowed: {string.Join(", ", columns.Keys)}.");
        }

        var descending = query.Dir switch
        {
            null or "asc" => false,
            "desc" => true,
            _ => throw new DomainValidationException(nameof(ListQuery.Dir), "Direction must be 'asc' or 'desc'."),
        };

        return column(source, descending);
    }
}
