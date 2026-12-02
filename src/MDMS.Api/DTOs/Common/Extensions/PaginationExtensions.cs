using MDMS.Api.DTOs.Common;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Common.Extensions;

public static class PaginationExtensions
{
    public static async Task<PaginatedResponse<TDto>>
        ToPaginatedResponseAsync<TEntity, TDto>(
            this IQueryable<TEntity> query,
            PageRequest request,
            Func<TEntity, TDto> mapper,
            CancellationToken ct = default)
    {
        request.Validate();

        var totalItems = await query.CountAsync(ct);

        var totalPages = Math.Max(
            1,
            (int)Math.Ceiling(
                totalItems / (double)request.PageSize));

        var entities = await query
            .Skip(request.Offset)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var data = entities
            .Select(mapper)
            .ToList();

        int? previousPage = request.Page > 1
            ? Math.Min(request.Page - 1, totalPages)
            : null;

        int? nextPage = request.Page < totalPages
            ? request.Page + 1
            : null;

        return new PaginatedResponse<TDto>(
            First: 1,
            Prev: previousPage,
            Next: nextPage,
            Last: totalPages,
            Pages: totalPages,
            Items: totalItems,
            Data: data
        );
    }
}