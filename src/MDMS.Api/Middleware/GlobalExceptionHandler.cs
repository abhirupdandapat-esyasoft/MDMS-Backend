using MDMS.Api.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MDMS.Api.Middleware;

public sealed class GlobalExceptionHandler
    : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken ct)
    {
        var (status, title, detail) = exception switch
        {
            RequestValidationException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                exception.Message
            ),

            AuthenticationFailedException => (
                StatusCodes.Status401Unauthorized,
                "Authentication failed",
                exception.Message
            ),

            ForbiddenException => (
                StatusCodes.Status403Forbidden,
                "Access denied",
                exception.Message
            ),

            NotFoundException => (
                StatusCodes.Status404NotFound,
                "Resource not found",
                exception.Message
            ),

            ConflictException => (
                StatusCodes.Status409Conflict,
                "Conflict",
                exception.Message
            ),

            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Concurrency conflict",
                "The record was modified by another operation."
            ),

            DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation
                }
            } => (
                StatusCodes.Status409Conflict,
                "Duplicate record",
                "A record with the same unique value already exists."
            ),

            DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.ForeignKeyViolation
                }
            } => (
                StatusCodes.Status409Conflict,
                "Relationship conflict",
                "The operation conflicts with a related record."
            ),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal server error",
                "An unexpected error occurred."
            )
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception. TraceId: {TraceId}",
                httpContext.TraceIdentifier);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path.Value
        };

        problem.Extensions["traceId"] =
            httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = status;

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: ct);

        return true;
    }
}