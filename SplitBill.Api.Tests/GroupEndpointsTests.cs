using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SplitBill.Application.DTOs;
using SplitBill.Domain.Enums;

namespace SplitBill.Api.Tests;

public sealed class GroupEndpointsTests(SplitBillApiFactory factory)
    : IClassFixture<SplitBillApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task CreateGetAndAddMember_RoundTripsThroughPostgres()
    {
        var createRequest = new CreateGroupRequest(
            Name: "Pokhara Weekend",
            Currency: CurrencyCode.NPR,
            MemberNames: ["Bob", "Charlie"],
            CurrentUserDisplayName: "Alice");

        var createResponse = await _client.PostAsJsonAsync("/api/groups", createRequest, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<ExpenseGroupDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Pokhara Weekend", created.Name);
        Assert.Equal(3, created.Members.Count);

        var addMemberResponse = await _client.PostAsJsonAsync(
            $"/api/groups/{created.GroupId}/members",
            new AddMemberRequest("Dave"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, addMemberResponse.StatusCode);

        var detail = await _client.GetFromJsonAsync<ExpenseGroupDetailDto>(
            $"/api/groups/{created.GroupId}",
            JsonOptions);

        Assert.NotNull(detail);
        Assert.Equal(4, detail.Members.Count);
        Assert.Empty(detail.SuggestedSettlements);
    }

    [Fact]
    public async Task AddDuplicateMember_Returns409ProblemDetails()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/api/groups",
            new CreateGroupRequest("Duplicate Test", CurrencyCode.USD, ["Bob"], "Alice"),
            JsonOptions);
        var created = await createResponse.Content.ReadFromJsonAsync<ExpenseGroupDto>(JsonOptions);
        Assert.NotNull(created);

        var dupResponse = await _client.PostAsJsonAsync(
            $"/api/groups/{created.GroupId}/members",
            new AddMemberRequest("bob"),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, dupResponse.StatusCode);
    }
}
