using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SplitBill.Application.DTOs;
using SplitBill.Domain.Enums;

namespace SplitBill.Api.Tests;

public sealed class LedgerIdempotencyAndConcurrencyTests(SplitBillApiFactory factory)
    : IClassFixture<SplitBillApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task PostExpense_WithDuplicateIdempotencyKey_ReplaysWithoutDoubleMutatingBalances()
    {
        var groupRes = await _client.PostAsJsonAsync(
            "/api/groups",
            new CreateGroupRequest("Idempotency Group", CurrencyCode.NPR, ["Bob", "Charlie"], "Alice"),
            JsonOptions);
        var group = await groupRes.Content.ReadFromJsonAsync<ExpenseGroupDto>(JsonOptions);
        Assert.NotNull(group);

        var alice = group.Members.Single(m => m.DisplayName == "Alice");
        var bob = group.Members.Single(m => m.DisplayName == "Bob");
        var charlie = group.Members.Single(m => m.DisplayName == "Charlie");

        var expenseRequest = new CreateExpenseRequest(
            GroupId: group.GroupId,
            Title: "Dinner",
            TotalAmount: 90.00m,
            PaidByAccountId: alice.AccountId,
            SplitMode: SplitMode.Equal,
            Allocations:
            [
                new ExpenseSplitAllocationRequest(alice.AccountId, 0m),
                new ExpenseSplitAllocationRequest(bob.AccountId, 0m),
                new ExpenseSplitAllocationRequest(charlie.AccountId, 0m)
            ]);

        var key = $"idem-{Guid.NewGuid():N}";

        var first = await SendWithIdempotencyKeyAsync(
            HttpMethod.Post, $"/api/groups/{group.GroupId}/expenses", expenseRequest, key);
        var second = await SendWithIdempotencyKeyAsync(
            HttpMethod.Post, $"/api/groups/{group.GroupId}/expenses", expenseRequest, key);

        Assert.True(first.IsSuccessStatusCode);
        Assert.True(second.IsSuccessStatusCode);

        var entry1 = await first.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
        var entry2 = await second.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
        Assert.NotNull(entry1);
        Assert.NotNull(entry2);
        Assert.Equal(entry1.JournalEntryId, entry2.JournalEntryId);

        var detail = await _client.GetFromJsonAsync<ExpenseGroupDetailDto>(
            $"/api/groups/{group.GroupId}", JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(60.00m, detail.Members.Single(m => m.AccountId == alice.AccountId).NetBalance);
        Assert.Equal(-30.00m, detail.Members.Single(m => m.AccountId == bob.AccountId).NetBalance);
        Assert.Equal(-30.00m, detail.Members.Single(m => m.AccountId == charlie.AccountId).NetBalance);
        Assert.Equal(2, detail.SuggestedSettlements.Count);
    }

    [Fact]
    public async Task PostSettlementAndReversal_UpdatesAndRestoresBalances()
    {
        var groupRes = await _client.PostAsJsonAsync(
            "/api/groups",
            new CreateGroupRequest("Settlement Group", CurrencyCode.USD, ["Bob"], "Alice"),
            JsonOptions);
        var group = await groupRes.Content.ReadFromJsonAsync<ExpenseGroupDto>(JsonOptions);
        Assert.NotNull(group);

        var alice = group.Members.Single(m => m.DisplayName == "Alice");
        var bob = group.Members.Single(m => m.DisplayName == "Bob");

        var expRes = await SendWithIdempotencyKeyAsync(
            HttpMethod.Post,
            $"/api/groups/{group.GroupId}/expenses",
            new CreateExpenseRequest(
                group.GroupId, "Taxi", 40.00m, alice.AccountId, SplitMode.Exact,
                [new ExpenseSplitAllocationRequest(bob.AccountId, 40.00m)]),
            $"idem-{Guid.NewGuid():N}");
        var expenseEntry = await expRes.Content.ReadFromJsonAsync<JournalEntryDto>(JsonOptions);
        Assert.NotNull(expenseEntry);

        var settleRes = await SendWithIdempotencyKeyAsync(
            HttpMethod.Post,
            $"/api/groups/{group.GroupId}/settlements",
            new RecordSettlementRequest(group.GroupId, bob.AccountId, alice.AccountId, 40.00m),
            $"idem-{Guid.NewGuid():N}");
        Assert.True(settleRes.IsSuccessStatusCode);

        var settledDetail = await _client.GetFromJsonAsync<ExpenseGroupDetailDto>(
            $"/api/groups/{group.GroupId}", JsonOptions);
        Assert.NotNull(settledDetail);
        Assert.All(settledDetail.Members, m => Assert.Equal(0.00m, m.NetBalance));
        Assert.Empty(settledDetail.SuggestedSettlements);

        var revRes = await SendWithIdempotencyKeyAsync<object>(
            HttpMethod.Post,
            $"/api/groups/{group.GroupId}/journal/{expenseEntry.JournalEntryId}/reverse",
            body: null,
            $"idem-{Guid.NewGuid():N}");
        Assert.True(revRes.IsSuccessStatusCode);

        var afterRev = await _client.GetFromJsonAsync<ExpenseGroupDetailDto>(
            $"/api/groups/{group.GroupId}", JsonOptions);
        Assert.NotNull(afterRev);
        Assert.Equal(-40.00m, afterRev.Members.Single(m => m.AccountId == alice.AccountId).NetBalance);
        Assert.Equal(40.00m, afterRev.Members.Single(m => m.AccountId == bob.AccountId).NetBalance);
    }

    private Task<HttpResponseMessage> SendWithIdempotencyKeyAsync<T>(
        HttpMethod method, string url, T? body, string idempotencyKey)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }
        return _client.SendAsync(request);
    }
}
