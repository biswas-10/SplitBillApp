using SplitBill.Domain.Entities;
using SplitBill.Domain.Enums;

namespace SplitBill.Domain.Tests;

internal sealed class FakeTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;

    public FakeTimeProvider(DateTimeOffset initialUtcNow)
        => _utcNow = initialUtcNow.ToUniversalTime();

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
}

internal static class GroupTestFixtures
{
    public static readonly DateTimeOffset FixedUtc = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    public static (ExpenseGroup Group, MemberAccount Alice, MemberAccount Bob, MemberAccount Charlie) CreateThreeMemberGroup(
        CurrencyCode currency = CurrencyCode.NPR,
        FakeTimeProvider? clock = null)
    {
        var group = ExpenseGroup.Create(
            "Pokhara Trip",
            currency,
            currentUserDisplayName: "Alice",
            memberNames: ["Bob", "Charlie"],
            timeProvider: clock ?? new FakeTimeProvider(FixedUtc));

        var alice = group.Members.Single(m => m.DisplayName == "Alice");
        var bob = group.Members.Single(m => m.DisplayName == "Bob");
        var charlie = group.Members.Single(m => m.DisplayName == "Charlie");

        return (group, alice, bob, charlie);
    }
}