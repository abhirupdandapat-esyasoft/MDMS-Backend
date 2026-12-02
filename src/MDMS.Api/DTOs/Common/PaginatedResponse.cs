namespace MDMS.Api.DTOs.Common;

public sealed record PaginatedResponse<T>(
    int First,
    int? Prev,
    int? Next,
    int Last,
    int Pages,
    int Items,
    IReadOnlyList<T> Data
);