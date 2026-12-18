using ArumBank.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ArumBank.API.Middleware;

/// <summary>
/// Maps every failure to an RFC 7807 ProblemDetails response.
/// Stack traces and internal messages are never exposed outside Development.
/// </summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment env,
    IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var (status, title, detail, extensions) = Map(exception);

        if (status >= 500)
            logger.LogError(exception, "Unhandled error {Status} on {Path}", status, httpContext.Request.Path);
        else
            logger.LogWarning("Request failed {Status} {Title}: {Message}", status, title, exception.Message);

        httpContext.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Type = $"https://httpstatuses.io/{status}"
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        foreach (var (k, v) in extensions) problem.Extensions[k] = v;
        if (env.IsDevelopment() && status >= 500) problem.Extensions["exception"] = exception.ToString();

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private (int Status, string Title, string Detail, Dictionary<string, object?> Ext) Map(Exception ex)
    {
        var ext = new Dictionary<string, object?>();
        switch (ex)
        {
            case ValidationException ve:
                ext["errors"] = ve.Errors.GroupBy(e => e.PropertyName)
                                         .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                return (422, "Validation failed", "One or more validation errors occurred.", ext);

            case DomainException de:
                ext["code"] = de.Code;
                return (de.StatusCode, de.Code.Replace('_', ' '), de.Message, ext);

            case UnauthorizedAccessException:
                return (401, "Unauthorized", "Authentication is required or invalid.", ext);

            case DbUpdateConcurrencyException:
                return (409, "Concurrency conflict",
                    "The record was modified by someone else. Reload it and try again.", ext);

            case SqlException sql:
                return MapSql(sql, ext);

            case BadHttpRequestException bad:
                return (400, "Bad request", bad.Message, ext);

            case OperationCanceledException:
                return (499, "Client closed request", "The request was cancelled.", ext);

            default:
                return (500, "Internal server error",
                    env.IsDevelopment() ? ex.Message : "An unexpected error occurred. Quote the traceId when contacting support.",
                    ext);
        }
    }

    /// <summary>Custom errors 50001-50095 are raised by the stored procedures / triggers via THROW.</summary>
    private (int, string, string, Dictionary<string, object?>) MapSql(SqlException sql, Dictionary<string, object?> ext)
    {
        ext["sqlError"] = sql.Number;
        var number = sql.Number;

        if (number is >= 50000 and <= 50999)
        {
            var status = number switch
            {
                50001 or 50005 or 50070 => 400,                                  // bad input
                50002 or 50040 or 50060 or 50061 or 50062 or 50071 or 50074
                    or 50080 or 50082 or 50090 or 50091 or 50094 => 404,        // not found
                50041 or 50075 or 50093 or 50095 or 50030 or 50031 => 409,      // already done / immutable
                _ => 422                                                         // rule violation (limits, funds, status...)
            };
            // These messages are authored by us in the DB and are safe to show to the client.
            return (status, status == 404 ? "Resource not found" : "Business rule violation", sql.Message, ext);
        }

        return number switch
        {
            2601 or 2627 => (409, "Duplicate value", "A record with the same unique value already exists.", ext),
            547 => (409, "Constraint violation", "The operation violates a data constraint.", ext),
            1205 => (503, "Temporary conflict", "The database was busy. Please retry.", ext),
            -2 => (504, "Database timeout", "The database did not respond in time.", ext),
            _ => (500, "Database error",
                  env.IsDevelopment() ? sql.Message : "A database error occurred.", ext)
        };
    }
}
