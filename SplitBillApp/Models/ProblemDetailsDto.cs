namespace SplitBillApp.Models;

/// <summary>
/// RFC 7807 ProblemDetails payload returned by the ASP.NET Core Web API.
/// </summary>
public sealed record ProblemDetailsDto(
    string? Type,
    string? Title,
    int? Status,
    string? Detail,
    string? Instance,
    string? TraceId = null);