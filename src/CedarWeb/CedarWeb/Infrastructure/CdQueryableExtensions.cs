using System.Linq.Expressions;
using System.Text.Json;
using CedarWeb.Client.Components.CdSearchPanel;
using Microsoft.EntityFrameworkCore;

namespace CedarWeb.Infrastructure;

public static class CdQueryableExtensions
{
    private static readonly JsonSerializerOptions FilterJsonOptions = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<CdSearchFilterDto> ParseSearchFilters(string? filters)
    {
        if (string.IsNullOrWhiteSpace(filters))
        {
            return Array.Empty<CdSearchFilterDto>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<CdSearchFilterDto>>(filters, FilterJsonOptions)
                ?? new List<CdSearchFilterDto>();
        }
        catch
        {
            return Array.Empty<CdSearchFilterDto>();
        }
    }

    public static IQueryable<T> ApplyStringFilter<T>(
        this IQueryable<T> query,
        Expression<Func<T, string?>> selector,
        string? op,
        string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return query;
        }

        var normalizedOp = op?.ToLowerInvariant() ?? "";
        var containsMethod = typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;
        var lowerMethod = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;
        var param = selector.Parameters[0];
        var prop = selector.Body;
        var propLower = Expression.Call(prop, lowerMethod);
        var coalesced = Expression.Coalesce(prop, Expression.Constant(string.Empty, typeof(string)));
        var coalescedLower = Expression.Call(coalesced, lowerMethod);
        var loweredValue = Expression.Constant(value.ToLowerInvariant(), typeof(string));
        var contains = Expression.Call(coalescedLower, containsMethod, loweredValue);

        Expression<Func<T, bool>>? predicate = normalizedOp switch
        {
            "contains" => Expression.Lambda<Func<T, bool>>(contains, param),
            "notcontains" => Expression.Lambda<Func<T, bool>>(Expression.Not(contains), param),
            "eq" => Expression.Lambda<Func<T, bool>>(
                Expression.Equal(propLower, loweredValue), param),
            "noteq" => Expression.Lambda<Func<T, bool>>(
                Expression.NotEqual(propLower, loweredValue), param),
            _ => null,
        };

        return predicate is null ? query : query.Where(predicate);
    }

    public static IQueryable<T> ApplyBoolFilter<T>(
        this IQueryable<T> query,
        Expression<Func<T, bool>> selector,
        string? op)
    {
        var normalizedOp = op?.ToLowerInvariant() ?? "";
        var param = selector.Parameters[0];
        var prop = selector.Body;

        Expression<Func<T, bool>>? predicate = normalizedOp switch
        {
            "istrue" => Expression.Lambda<Func<T, bool>>(prop, param),
            "isfalse" => Expression.Lambda<Func<T, bool>>(Expression.Not(prop), param),
            _ => null,
        };

        return predicate is null ? query : query.Where(predicate);
    }

    public static async Task<(List<T> Items, int TotalCount)> ToPageAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 1000);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }
}
