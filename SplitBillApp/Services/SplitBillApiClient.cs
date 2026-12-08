using System.Net.Http.Json;
using SplitBillApp.Models;

namespace SplitBillApp.Services;

public sealed class SplitBillApiClient(HttpClient httpClient) : ISplitBillApiClient
{
    public async Task<ExpenseGroupDto> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var response = await httpClient.PostAsJsonAsync("api/groups", request, ProblemDetailsParser.JsonOptions, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<ExpenseGroupDto>(response, ct);
    }

    public async Task<IReadOnlyList<ExpenseGroupDto>> GetGroupsAsync(CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync("api/groups", ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<IReadOnlyList<ExpenseGroupDto>>(response, ct);
    }

    public async Task<ExpenseGroupDetailDto> GetGroupDetailAsync(Guid groupId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/groups/{groupId}", ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<ExpenseGroupDetailDto>(response, ct);
    }

    public async Task<MemberAccountDto> InviteMemberAsync(
        Guid groupId,
        AddMemberRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var response = await httpClient.PostAsJsonAsync(
            $"api/groups/{groupId}/members", request, ProblemDetailsParser.JsonOptions, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<MemberAccountDto>(response, ct);
    }

    public async Task<IReadOnlyList<PendingInvitationDto>> GetPendingInvitationsAsync(CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync("api/invitations/pending", ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<IReadOnlyList<PendingInvitationDto>>(response, ct);
    }

    public async Task<MemberAccountDto> AcceptInvitationAsync(Guid groupId, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/invitations/{groupId}/accept");
        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<MemberAccountDto>(response, ct);
    }

    public async Task<MemberAccountDto> DeclineInvitationAsync(Guid groupId, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/invitations/{groupId}/decline");
        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<MemberAccountDto>(response, ct);
    }

    public async Task<MemberAccountDto> FreezeMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/groups/{groupId}/members/{accountId}/freeze");
        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<MemberAccountDto>(response, ct);
    }

    public async Task<MemberAccountDto> UnfreezeMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/groups/{groupId}/members/{accountId}/unfreeze");
        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<MemberAccountDto>(response, ct);
    }

    public async Task<ExpenseGroupDto> ArchiveGroupAsync(Guid groupId, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"api/groups/{groupId}/archive");
        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<ExpenseGroupDto>(response, ct);
    }

    public async Task<IReadOnlyList<JournalEntryDto>> GetJournalAsync(Guid groupId, CancellationToken ct = default)
    {
        using var response = await httpClient.GetAsync($"api/groups/{groupId}/journal", ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<IReadOnlyList<JournalEntryDto>>(response, ct);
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
            Content = JsonContent.Create(request, options: ProblemDetailsParser.JsonOptions)
        };
        msg.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey.Trim());

        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<JournalEntryDto>(response, ct);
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
            Content = JsonContent.Create(request, options: ProblemDetailsParser.JsonOptions)
        };
        msg.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey.Trim());

        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<JournalEntryDto>(response, ct);
    }

    public async Task<JournalEntryDto> ReverseJournalEntryAsync(
        Guid groupId,
        Guid journalEntryId,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);

        using var msg = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/groups/{groupId}/journal/{journalEntryId}/reverse");
        msg.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey.Trim());

        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<JournalEntryDto>(response, ct);
    }
}
