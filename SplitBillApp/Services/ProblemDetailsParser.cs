using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SplitBillApp.Services;

internal static class ProblemDetailsParser
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<T> ReadRequiredJsonAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw await ParseExceptionAsync(response, ct);
        }

        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
        return result ?? throw new ApiException(
            response.StatusCode,
            "Empty Response",
            "The server returned an empty response body.",
            "EMPTY_RESPONSE");
    }

    public static async Task<ApiException> ParseExceptionAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var rawBody = string.Empty;
        try
        {
            rawBody = await response.Content.ReadAsStringAsync(ct);
            if (!string.IsNullOrWhiteSpace(rawBody))
            {
                var problem = JsonSerializer.Deserialize<ProblemDetailsPayload>(rawBody, JsonOptions);
                if (problem is not null)
                {
                    var extensions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    var errorCode = response.StatusCode == HttpStatusCode.Unauthorized
                        ? "UNAUTHORIZED"
                        : "HTTP_ERROR";

                    if (problem.Extensions is not null)
                    {
                        foreach (var kvp in problem.Extensions)
                        {
                            var val = kvp.Value.ValueKind == JsonValueKind.String
                                ? kvp.Value.GetString() ?? string.Empty
                                : kvp.Value.ToString();

                            extensions[kvp.Key] = val;

                            if (string.Equals(kvp.Key, "errorCode", StringComparison.OrdinalIgnoreCase) &&
                                !string.IsNullOrWhiteSpace(val))
                            {
                                errorCode = val;
                            }
                        }
                    }

                    return new ApiException(
                        response.StatusCode,
                        problem.Title ?? response.ReasonPhrase ?? "Request Failed",
                        problem.Detail ?? problem.Title ?? "The request could not be completed.",
                        errorCode,
                        extensions);
                }
            }
        }
        catch (JsonException)
        {
        }

        return new ApiException(
            response.StatusCode,
            response.ReasonPhrase ?? $"HTTP {(int)response.StatusCode}",
            string.IsNullOrWhiteSpace(rawBody) ? $"Request failed with HTTP {(int)response.StatusCode}." : rawBody,
            response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "UNAUTHORIZED",
                HttpStatusCode.Forbidden => "FORBIDDEN",
                HttpStatusCode.Conflict => "CONCURRENCY_CONFLICT",
                _ => "HTTP_ERROR"
            });
    }

    private sealed class ProblemDetailsPayload
    {
        public string? Title { get; init; }
        public string? Detail { get; init; }
        public int? Status { get; init; }
        public string? Instance { get; init; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? Extensions { get; init; }
    }
}
