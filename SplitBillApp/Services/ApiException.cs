using System.Net;
using System.Text;

namespace SplitBillApp.Services;

// LEARN: Typed exception representing RFC 7807 ProblemDetails returned by SplitBill.Api.
// ViewModels catch ApiException instead of raw HttpRequestException so they can show exact
// server validation details and branch cleanly on ErrorCode (e.g., ACCOUNT_FROZEN).
public sealed class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string Title { get; }
    public string Detail { get; }
    public string ErrorCode { get; }
    public string RawErrorCode { get; }
    public IReadOnlyDictionary<string, string> Extensions { get; }

    public ApiException(
        HttpStatusCode statusCode,
        string title,
        string detail,
        string errorCode,
        IReadOnlyDictionary<string, string>? extensions = null,
        Exception? innerException = null)
        : base(string.IsNullOrWhiteSpace(detail) ? title : detail, innerException)
    {
        StatusCode = statusCode;
        Title = title;
        Detail = detail;
        RawErrorCode = errorCode;
        ErrorCode = NormalizeErrorCode(errorCode);
        Extensions = extensions ?? new Dictionary<string, string>();
    }

    // LEARN: GlobalExceptionHandler emits PascalCase DomainErrorCodes ("AccountFrozen",
    // "SplitSumMismatch") alongside SCREAMING_SNAKE_CASE codes ("CONCURRENCY_CONFLICT").
    // Normalizing both to SCREAMING_SNAKE_CASE keeps UI error-handling consistent.
    private static string NormalizeErrorCode(string rawCode)
    {
        if (string.IsNullOrWhiteSpace(rawCode))
        {
            return "UNKNOWN_ERROR";
        }

        if (rawCode.Contains('_'))
        {
            return rawCode.Trim().ToUpperInvariant();
        }

        var sb = new StringBuilder(rawCode.Length + 4);
        for (var i = 0; i < rawCode.Length; i++)
        {
            var ch = rawCode[i];
            if (i > 0 && char.IsUpper(ch) && char.IsLower(rawCode[i - 1]))
            {
                sb.Append('_');
            }

            sb.Append(char.ToUpperInvariant(ch));
        }

        return sb.ToString();
    }
}
