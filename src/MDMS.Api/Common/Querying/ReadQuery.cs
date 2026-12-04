
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Common;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Common.Querying;

public static class ReadQuery
{
    private const int MaxCollectionSize = 2000;

    public static async Task<object> ExecuteAsync<T>(
        IQueryable<T> query,
        IQueryCollection parameters,
        string? id,
        CancellationToken ct)
        where T : class
    {
        if (id is not null)
        {
            var entity = await ApplyFilter(
                    query, "id", "eq", id)
                .SingleOrDefaultAsync(ct);

            return entity
                ?? throw new NotFoundException(
                    $"Record '{id}' was not found.");
        }

        var (filtered, page) = Prepare(
            query, parameters);

        if (page is null)
        {
            var rows = await filtered
                .Take(MaxCollectionSize + 1)
                .ToListAsync(ct);

            ValidateCollectionSize(rows.Count);

            return rows;
        }

        var count = await filtered.CountAsync(ct);

        var data = await filtered
            .Skip(page.Offset)
            .Take(page.PageSize)
            .ToListAsync(ct);

        return BuildPage(page, count, data);
    }

    public static object ExecuteLocal<T>(
        IEnumerable<T> rows,
        IQueryCollection parameters,
        string? id)
        where T : class
    {
        var query = rows.AsQueryable();

        if (id is not null)
        {
            return ApplyFilter(query, "id", "eq", id)
                .SingleOrDefault()
                ?? throw new NotFoundException(
                    $"Record '{id}' was not found.");
        }

        var (filtered, page) = Prepare(
            query, parameters);

        if (page is null)
        {
            var data = filtered
                .Take(MaxCollectionSize + 1)
                .ToList();

            ValidateCollectionSize(data.Count);

            return data;
        }

        var count = filtered.Count();

        var items = filtered
            .Skip(page.Offset)
            .Take(page.PageSize)
            .ToList();

        return BuildPage(page, count, items);
    }

    private static (
        IQueryable<T> Query,
        PageRequest? Page
    ) Prepare<T>(
        IQueryable<T> query,
        IQueryCollection parameters)
    {
        foreach (var pair in parameters)
        {
            if (pair.Value.Count != 1)
            {
                throw new RequestValidationException(
                    $"Provide one value for '{pair.Key}'.");
            }

            if (pair.Key is "_page" or "_per_page" or "_sort")
                continue;

            var parts = pair.Key.Split(':');

            if (parts.Length > 2)
            {
                throw new RequestValidationException(
                    $"Invalid filter '{pair.Key}'.");
            }

            var field = parts[0];

            var operation = parts.Length == 2
                ? parts[1]
                : "eq";

            query = ApplyFilter(
                query,
                field,
                operation,
                pair.Value.ToString());
        }

        var sort = parameters.TryGetValue(
            "_sort", out var sortValue)
            ? sortValue.ToString()
            : "id";

        query = ApplySorting(query, sort);

        var hasPage = parameters.ContainsKey("_page");

        var hasPageSize =
            parameters.ContainsKey("_per_page");

        if (!hasPage && !hasPageSize)
            return (query, null);

        var page = new PageRequest(
            ParseInt(parameters, "_page", 1),
            ParseInt(parameters, "_per_page", 10));

        page.Validate();

        return (query, page);
    }

    private static IQueryable<T> ApplyFilter<T>(
        IQueryable<T> query,
        string field,
        string operation,
        string rawValue)
    {
        var property = FindProperty<T>(field);

        var parameter = Expression.Parameter(
            typeof(T), "x");

        var member = Expression.Property(
            parameter, property);

        Expression condition;

        if (operation == "contains")
        {
            if (property.PropertyType != typeof(string))
            {
                throw new RequestValidationException(
                    $"Contains is not supported for '{field}'.");
            }

            var notNull = Expression.NotEqual(
                member,
                Expression.Constant(null, typeof(string)));

            var lower = Expression.Call(
                member,
                nameof(string.ToLower),
                Type.EmptyTypes);

            var contains = Expression.Call(
                lower,
                nameof(string.Contains),
                Type.EmptyTypes,
                Expression.Constant(
                    rawValue.ToLowerInvariant()));

            condition = Expression.AndAlso(
                notNull, contains);
        }
        else
        {
            var value = CreateValueExpression(
                rawValue,
                property.PropertyType);

            try
            {
                condition = operation switch
                {
                    "eq" => Expression.Equal(member, value),

                    "ne" => Expression.NotEqual(member, value),

                    "gte" => Expression.GreaterThanOrEqual(
                        member, value),

                    "lte" => Expression.LessThanOrEqual(
                        member, value),

                    "gt" => Expression.GreaterThan(
                        member, value),

                    "lt" => Expression.LessThan(
                        member, value),

                    _ => throw new RequestValidationException(
                        $"Unsupported filter '{operation}'.")
                };
            }
            catch (InvalidOperationException)
            {
                throw new RequestValidationException(
                    $"Filter '{operation}' is invalid for '{field}'.");
            }
        }

        var predicate =
            Expression.Lambda<Func<T, bool>>(
                condition, parameter);

        return query.Where(predicate);
    }

    private static IQueryable<T> ApplySorting<T>(
        IQueryable<T> query,
        string sort)
    {
        var fields = sort.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries
            | StringSplitOptions.TrimEntries);

        if (fields.Length == 0 || fields.Length > 4)
        {
            throw new RequestValidationException(
                "Provide between one and four sort fields.");
        }

        bool first = true;
        bool includesId = false;

        foreach (var item in fields)
        {
            var descending = item.StartsWith("-");

            var field = descending
                ? item[1..]
                : item;

            var property = FindProperty<T>(field);

            includesId |= property.Name.Equals(
                "Id",
                StringComparison.OrdinalIgnoreCase);

            query = OrderByProperty(
                query, property, descending, first);

            first = false;
        }

        if (!includesId)
        {
            query = OrderByProperty(
                query,
                FindProperty<T>("id"),
                descending: false,
                first: false);
        }

        return query;
    }

    private static IQueryable<T> OrderByProperty<T>(
        IQueryable<T> query,
        PropertyInfo property,
        bool descending,
        bool first)
    {
        var parameter = Expression.Parameter(
            typeof(T), "x");

        var member = Expression.Property(
            parameter, property);

        var selector = Expression.Lambda(
            member, parameter);

        var method = first
            ? descending
                ? nameof(Queryable.OrderByDescending)
                : nameof(Queryable.OrderBy)
            : descending
                ? nameof(Queryable.ThenByDescending)
                : nameof(Queryable.ThenBy);

        var expression = Expression.Call(
            typeof(Queryable),
            method,
            new[] { typeof(T), property.PropertyType },
            query.Expression,
            Expression.Quote(selector));

        return query.Provider.CreateQuery<T>(
            expression);
    }

    private static PropertyInfo FindProperty<T>(
        string field)
    {
        return typeof(T).GetProperty(
            field,
            BindingFlags.Public
            | BindingFlags.Instance
            | BindingFlags.IgnoreCase)
            ?? throw new RequestValidationException(
                $"Unknown query field '{field}'.");
    }

    private static Expression CreateValueExpression(
        string rawValue,
        Type propertyType)
    {
        var underlyingType =
            Nullable.GetUnderlyingType(propertyType);

        var type = underlyingType ?? propertyType;

        object value;

        try
        {
            if (type == typeof(string))
            {
                value = rawValue;
            }
            else if (type == typeof(DateOnly))
            {
                value = DateOnly.ParseExact(
                    rawValue,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture);
            }
            else if (type == typeof(DateTime))
            {
                value = DateTimeOffset.Parse(
                    rawValue,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal
                ).UtcDateTime;
            }
            else
            {
                value = Convert.ChangeType(
                    rawValue,
                    type,
                    CultureInfo.InvariantCulture)!;
            }
        }
        catch (Exception ex) when (
            ex is FormatException
            or OverflowException
            or InvalidCastException
            or ArgumentException)
        {
            throw new RequestValidationException(
                $"Invalid value '{rawValue}' for {type.Name}.");
        }

        var constant = Expression.Constant(value, type);

        return underlyingType is null
            ? constant
            : Expression.Convert(constant, propertyType);
    }

    private static int ParseInt(
        IQueryCollection parameters,
        string key,
        int fallback)
    {
        if (!parameters.TryGetValue(key, out var raw))
            return fallback;

        if (!int.TryParse(
            raw.ToString(),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var value))
        {
            throw new RequestValidationException(
                $"'{key}' must be an integer.");
        }

        return value;
    }

    private static PaginatedResponse<T> BuildPage<T>(
        PageRequest page,
        int count,
        IReadOnlyList<T> data)
    {
        var pages = Math.Max(
            1,
            (int)Math.Ceiling(
                count / (double)page.PageSize));

        return new PaginatedResponse<T>(
            First: 1,
            Prev: page.Page > 1
                ? Math.Min(page.Page - 1, pages)
                : null,
            Next: page.Page < pages
                ? page.Page + 1
                : null,
            Last: pages,
            Pages: pages,
            Items: count,
            Data: data
        );
    }

    private static void ValidateCollectionSize(int count)
    {
        if (count > MaxCollectionSize)
        {
            throw new RequestValidationException(
                "Collection is too large. Use pagination.");
        }
    }

    public static async Task<List<T>> ExportAsync<T>(
        IQueryable<T> query,
        IQueryCollection parameters,
        CancellationToken ct)
        where T : class
    {
        const int maxExportRows = 10000;

        var (filtered, _) = Prepare(
            query, parameters);

        var rows = await filtered
            .Take(maxExportRows + 1)
            .ToListAsync(ct);

        if (rows.Count > maxExportRows)
        {
            throw new RequestValidationException(
                "Export exceeds 10000 records. Apply more filters.");
        }

        return rows;
    }
}
