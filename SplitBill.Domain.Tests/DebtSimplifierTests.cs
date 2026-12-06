using SplitBill.Domain.Services;
using SplitBill.Domain.ValueObjects;
using Xunit;

namespace SplitBill.Domain.Tests;

public sealed class DebtSimplifierTests
{
    [Fact]
    public void Simplify_WhenAllZero_ReturnsEmpty()
    {
        var (group, _, _, _) = GroupTestFixtures.CreateThreeMemberGroup();

        var suggestions = DebtSimplifier.Simplify(group.Members);

        Assert.Empty(suggestions);
    }

    [Fact]
    public void Simplify_CircularDebts_MinimizesToSingleTransfer()
    {
        var (group, alice, bob, charlie) = GroupTestFixtures.CreateThreeMemberGroup();

        // Bob pays 20 for Alice -> Alice -20, Bob +20
        LedgerDomainService.PostExactExpense(
            group, "Ticket 1", 20.00m, bob.AccountId,
            [new ExpenseSplitAllocation(alice.AccountId, 20.00m)], "idem-1");

        // Charlie pays 20 for Bob -> Bob 0, Charlie +20
        LedgerDomainService.PostExactExpense(
            group, "Ticket 2", 20.00m, charlie.AccountId,
            [new ExpenseSplitAllocation(bob.AccountId, 20.00m)], "idem-2");

        // Net state: Alice = -20, Bob = 0, Charlie = +20
        var suggestions = DebtSimplifier.Simplify(group.Members);

        var single = Assert.Single(suggestions);
        Assert.Equal(alice.AccountId, single.FromAccountId);
        Assert.Equal(charlie.AccountId, single.ToAccountId);
        Assert.Equal(20.00m, single.Amount);
    }

    [Fact]
    public void Simplify_ApplyingAllSuggestedSettlements_ZeroesEveryMemberBalance()
    {
        var (group, alice, bob, charlie) = GroupTestFixtures.CreateThreeMemberGroup();

        LedgerDomainService.PostEqualExpense(
            group, "Groceries", 100.00m, alice.AccountId,
            [alice.AccountId, bob.AccountId, charlie.AccountId], "idem-g1");

        LedgerDomainService.PostExactExpense(
            group, "Fuel", 45.00m, bob.AccountId,
            [
                new ExpenseSplitAllocation(alice.AccountId, 15.00m),
                new ExpenseSplitAllocation(charlie.AccountId, 30.00m)
            ], "idem-g2");

        var suggestions = DebtSimplifier.Simplify(group.Members);
        Assert.NotEmpty(suggestions);

        var idx = 0;
        foreach (var s in suggestions)
        {
            LedgerDomainService.PostSettlement(
                group, s.FromAccountId, s.ToAccountId, s.Amount, $"idem-clear-{idx++}");
        }

        Assert.All(group.Members, m => Assert.Equal(0.00m, m.NetBalance));
        Assert.Empty(DebtSimplifier.Simplify(group.Members));
    }
}