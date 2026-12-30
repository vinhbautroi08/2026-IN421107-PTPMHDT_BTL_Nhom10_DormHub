using DormHub.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace DormHub.Api.Middleware;

/// <summary>RFC 7807 responses with an errorCode.</summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (status, code, detail) = exception switch
        {
            DomainException d => (d.Status, d.ErrorCode, d.Message),
            ValidationException => (400, "VALIDATION_FAILED", "Some fields are invalid."),
            DbUpdateConcurrencyException => (409, "CONCURRENCY_CONFLICT", "Someone else changed this data. Reload and try again."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } p } =>
                p.ConstraintName?.Contains("contracts_student_id") == true
                    ? (409, "STUDENT_ALREADY_HAS_ACTIVE_CONTRACT", "The student already has an active contract.")
                    : (409, "DUPLICATE_DATA", "This record already exists."),
            _ => (500, "INTERNAL_ERROR", "Unexpected server error.")
        };
        if (status == 500) log.LogError(exception, "Unhandled exception");

        var problem = new ProblemDetails
        {
            Type = $"https://dormhub.dthu.edu.vn/errors/{code.ToLowerInvariant().Replace('_', '-')}",
            Title = status == 500 ? "Server Error" : "Domain Rule Violation",
            Status = status, Detail = detail, Instance = http.Request.Path
        };
        problem.Extensions["errorCode"] = code;
        if (exception is ValidationException v)
            problem.Extensions["errors"] = v.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        http.Response.StatusCode = status;
        await http.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json", ct);
        return true;
    }
}
