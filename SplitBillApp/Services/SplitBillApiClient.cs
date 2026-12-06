using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SplitBillApp.Models;

namespace SplitBillApp.Services;

// LEARN: HttpClient is injected via IHttpClientFactory (AddHttpClient<ISplitBillApiClient, SplitBillApiClient>).
// Do NOT dispose _httpClient here; IHttpClientFactory pools and recycles handlers automatically
// to avoid socket exhaustion on mobile devices.
public sealed class SplitBillApiClient(HttpClient httpClient) : ISplitBillApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<ExpenseGroupDto> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var response = await httpClient.PostAsJsonAsync("api/groups", request, JsonOptions, ct);
        return await ReadRequiredJsonAsync<ExpenseGroupDto>(response, ct);
    }

    public async Task<IReadOnlyList<ExpenseGroupDto>> GetGroupsAsync(CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync("api/groups", ct);
        return await ReadRequiredJsonAsync<IReadOnlyList<ExpenseGroupDto>>(response, ct);
    }

    public async Task<ExpenseGroupDetailDto> GetGroupDetailAsync(Guid groupId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/groups/{groupId}", ct);
        return await ReadRequiredJsonAsync<ExpenseGroupDetailDto>(response, ct);
    }

    public async Task<MemberAccountDto> AddMemberAsync(
        Guid groupId,
        AddMemberRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var response = await httpClient.PostAsJsonAsync(
            $"api/groups/{groupId}/members", request, JsonOptions, ct);
        return await ReadRequiredJsonAsync<MemberAccountDto>(response, ct);
    }

    public async Task<MemberAccountDto> FreezeMemberAsync(
        Guid groupId,
        Guid accountId,
        CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/groups/{groupId}/members/{accountId}/freeze");
        using var response = await httpClient.SendAsync(msg, ct);
        return await ReadRequiredJsonAsync<MemberAccountDto>(response, ct);
    }

    public async Task<MemberAccountDto> UnfreezeMemberAsync(
        Guid groupId,
        Guid accountId,
        CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/groups/{groupId}/members/{accountId}/unfreeze");
        using var response = await httpClient.SendAsync(msg, ct);
        return await ReadRequiredJsonAsync<MemberAccountDto>(response, ct);
    }

    public async Task<ExpenseGroupDto> ArchiveGroupAsync(Guid groupId, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/groups/{groupId}/archive");
        using var response = await httpClient.SendAsync(msg, ct);
        return await ReadRequiredJsonAsync<ExpenseGroupDto>(response, ct);
    }

    public async Task<IReadOnlyList<JournalEntryDto>> GetJournalAsync(Guid groupId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/groups/{groupId}/journal", ct);
        return await ReadRequiredJsonAsync<IReadOnlyList<JournalEntryDto>>(response, ct);
    }

    public async Task<JournalEntryDto> PostExpenseAsync(
        Guid groupId,
        CreateExpenseRequest request,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);

        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/groups/{groupId}/expenses")
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };
        msg.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey.Trim());

        using var response = await httpClient.SendAsync(msg, ct);
        return await ReadRequiredJsonAsync<JournalEntryDto>(response, ct);
    }

    public async Task<JournalEntryDto> PostSettlementAsync(
        Guid groupId,
        RecordSettlementRequest request,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);

        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/groups/{groupId}/settlements")
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };
        msg.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey.Trim());

        using var response = await httpClient.SendAsync(msg, ct);
        return await ReadRequiredJsonAsync<JournalEntryDto>(response, ct);
    }

    public async Task<JournalEntryDto> ReverseJournalEntryAsync(
        Guid groupId,
        Guid journalEntryId,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);

        // Empty body POST as required by SplitBill.Api
        using var msg = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/groups/{groupId}/journal/{journalEntryId}/reverse");
        msg.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey.Trim());

        using var response = await httpClient.SendAsync(msg, ct);
        return await ReadRequiredJsonAsync<JournalEntryDto>(response, ct);
    }

    private static async Task<T> ReadRequiredJsonAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw await ParseProblemDetailsExceptionAsync(response, ct);
        }

        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
        return result ?? throw new ApiException(
            response.StatusCode,
            "Empty Response",
            "The server returned an empty response body.",
            "EMPTY_RESPONSE");
    }

    private static async Task<ApiException> ParseProblemDetailsExceptionAsync(
        HttpResponseMessage response,
        CancellationToken ct)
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
                    var errorCode = "HTTP_ERROR";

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
            // Non-JSON error body (e.g., proxy HTML or empty 502): fall through safely.
        }

        return new ApiException(
            response.StatusCode,
            response.ReasonPhrase ?? $"HTTP {(int)response.StatusCode}",
            string.IsNullOrWhiteSpace(rawBody) ? $"Request failed with HTTP {(int)response.StatusCode}." : rawBody,
            response.StatusCode == HttpStatusCode.Conflict ? "CONCURRENCY_CONFLICT" : "HTTP_ERROR");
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
