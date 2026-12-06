using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SplitBill.Application.Exceptions;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Api.Middleware;

// LEARN: IExceptionHandler (.NET 8+) is the modern replacement for custom try/catch middleware.
// It converts Domain & Application exceptions into RFC 7807 ProblemDetails so your MAUI client
// receives consistent machine-readable error codes (errorCode + metadata).
internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problem = exception switch
        {
            DomainException domainEx => CreateDomainProblem(domainEx, httpContext),
            NotFoundException notFoundEx => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Resource Not Found",
                Detail = notFoundEx.Message,
                Extensions = { ["errorCode"] = "RESOURCE_NOT_FOUND" }
            },
            ConcurrencyConflictException conflictEx => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Concurrency Conflict",
                Detail = conflictEx.Message,
                Extensions = { ["errorCode"] = "CONCURRENCY_CONFLICT" }
            },
            RequestValidationException validationEx => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid Request",
                Detail = validationEx.Message,
                Extensions = { ["errorCode"] = validationEx.ErrorCode }
            },
            BadHttpRequestException badRequestEx => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Malformed Request",
                Detail = badRequestEx.Message,
                Extensions = { ["errorCode"] = "MALFORMED_REQUEST" }
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = "An unexpected error occurred.",
                Extensions = { ["errorCode"] = "INTERNAL_ERROR" }
            }
        };

        problem.Instance = httpContext.Request.Path;

        if (problem.Status >= 500)
        {
            logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            problem.Extensions.TryGetValue("errorCode", out var errorCode);
            logger.LogWarning("Handled business error {ErrorCode} on {Path}: {Detail}",
                errorCode,
                httpContext.Request.Path,
                problem.Detail);
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }

    private static ProblemDetails CreateDomainProblem(DomainException ex, HttpContext httpContext)
    {
        var status = ex.ErrorCode switch
        {
            DomainErrorCode.MemberNotFound => StatusCodes.Status404NotFound,
            DomainErrorCode.AccountFrozen or
            DomainErrorCode.GroupArchived or
            DomainErrorCode.DuplicateMemberName or
            DomainErrorCode.EntryAlreadyReversed or
            DomainErrorCode.CannotReverseReversalEntry => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = ex.ErrorCode.ToString(),
            Detail = ex.Message,
            Instance = httpContext.Request.Path
        };

        problem.Extensions["errorCode"] = ex.ErrorCode.ToString();
        foreach (var kvp in ex.Metadata)
        {
            problem.Extensions[kvp.Key] = kvp.Value;
        }

        return problem;
    }
}