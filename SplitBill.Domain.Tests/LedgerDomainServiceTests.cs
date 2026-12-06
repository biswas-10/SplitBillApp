using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;
using SplitBill.Domain.Services;
using SplitBill.Domain.ValueObjects;
using Xunit;

namespace SplitBill.Domain.Tests;

public sealed class LedgerDomainServiceTests
{
    [Fact]
    public void PostEqualExpense_PayerIncluded_UpdatesBalancesAndSumsToZero()
    {
        var (group, alice, bob, charlie) = GroupTestFixtures.CreateThreeMemberGroup();

        var entry = LedgerDomainService.PostEqualExpense(
            group,
            "Dinner",
            90.00m,
            alice.AccountId,
            [alice.AccountId, bob.AccountId, charlie.AccountId],
            "idem-exp-1");

        Assert.Equal(JournalEntryType.ExpenseSplit, entry.EntryType);
        Assert.Equal(JournalEntryStatus.Posted, entry.Status);
        Assert.Equal(4, entry.Lines.Count); // 1 CR payer + 3 DR participants
        Assert.Equal(0.00m, entry.Lines.Sum(l => l.SignedAmount));

        Assert.Equal(60.00m, alice.NetBalance);
        Assert.Equal(-30.00m, bob.NetBalance);
        Assert.Equal(-30.00m, charlie.NetBalance);
    }

    [Fact]
    public void PostExactExpense_PayerExcludedFromSplit_CreditsFullAmountToPayer()
    {
        var (group, alice, bob, charlie) = GroupTestFixtures.CreateThreeMemberGroup();

        var entry = LedgerDomainService.PostExactExpense(
            group,
            "Taxi for Bob and Charlie",
            100.00m,
            alice.AccountId,
            [
                new ExpenseSplitAllocation(bob.AccountId, 70.00m),
                new ExpenseSplitAllocation(charlie.AccountId, 30.00m)
            ],
            "idem-exp-2");

        Assert.Equal(3, entry.Lines.Count);
        Assert.Equal(100.00m, alice.NetBalance);
        Assert.Equal(-70.00m, bob.NetBalance);
        Assert.Equal(-30.00m, charlie.NetBalance);
    }

    [Fact]
    public void PostEqualExpense_OneCentAcrossThree_CreatesNoZeroLedgerLines()
    {
        var (group, alice, bob, charlie) = GroupTestFixtures.CreateThreeMemberGroup();

        var entry = LedgerDomainService.PostEqualExpense(
            group,
            "Tiny rounding test",
            0.01m,
            alice.AccountId,
            [alice.AccountId, bob.AccountId, charlie.AccountId],
            "idem-cent-1");

        Assert.Equal(2, entry.Lines.Count);
        Assert.All(entry.Lines, line => Assert.True(line.Amount > 0m));
        Assert.Equal(0.00m, group.Members.Sum(m => m.NetBalance));
    }

    [Fact]
    public void PostSettlement_MatchesMauiCreditDebitSignConvention()
    {
        var (group, alice, bob, _) = GroupTestFixtures.CreateThreeMemberGroup();
        LedgerDomainService.PostExactExpense(
            group,
            "Lunch",
            50.00m,
            alice.AccountId,
            [new ExpenseSplitAllocation(bob.AccountId, 50.00m)],
            "idem-exp-3");

        // Bob owes 50.00 (-50.00), Alice is owed 50.00 (+50.00).
        var settlement = LedgerDomainService.PostSettlement(
            group,
            fromAccountId: bob.AccountId,
            toAccountId: alice.AccountId,
            amount: 50.00m,
            idempotencyKey: "idem-settle-1");

        Assert.Equal(JournalEntryType.Settlement, settlement.EntryType);

        var payerLine = Assert.Single(settlement.Lines, l => l.AccountId == bob.AccountId);
        var payeeLine = Assert.Single(settlement.Lines, l => l.AccountId == alice.AccountId);

        Assert.Equal(LedgerDirection.Credit, payerLine.Direction);
        Assert.Equal(50.00m, payerLine.SignedAmount);
        Assert.Equal(LedgerDirection.Debit, payeeLine.Direction);
        Assert.Equal(-50.00m, payeeLine.SignedAmount);

        Assert.Equal(0.00m, alice.NetBalance);
        Assert.Equal(0.00m, bob.NetBalance);
    }

    [Fact]
    public void ReverseEntry_ForExpenseAndSettlement_RestoresExactPriorBalances()
    {
        var (group, alice, bob, charlie) = GroupTestFixtures.CreateThreeMemberGroup();

        var expense = LedgerDomainService.PostEqualExpense(
            group,
            "Hotel",
            90.00m,
            alice.AccountId,
            [alice.AccountId, bob.AccountId, charlie.AccountId],
            "idem-exp-4");

        var reversal = LedgerDomainService.ReverseEntry(group, expense, "idem-rev-1");

        Assert.Equal(JournalEntryType.Reversal, reversal.EntryType);
        Assert.Equal(expense.JournalEntryId, reversal.ReversedEntryId);
        Assert.Equal(JournalEntryStatus.Reversed, expense.Status);
        Assert.Equal(0.00m, alice.NetBalance);
        Assert.Equal(0.00m, bob.NetBalance);
        Assert.Equal(0.00m, charlie.NetBalance);
    }

    [Fact]
    public void ReverseEntry_TwiceOrReversingAReversal_IsBlocked()
    {
        var (group, alice, bob, _) = GroupTestFixtures.CreateThreeMemberGroup();
        var settlement = LedgerDomainService.PostSettlement(
            group, bob.AccountId, alice.AccountId, 20.00m, "idem-s-1");

        var reversal = LedgerDomainService.ReverseEntry(group, settlement, "idem-r-1");

        var doubleRevEx = Assert.Throws<DomainException>(() =>
            LedgerDomainService.ReverseEntry(group, settlement, "idem-r-2"));
        var revOfRevEx = Assert.Throws<DomainException>(() =>
            LedgerDomainService.ReverseEntry(group, reversal, "idem-r-3"));

        Assert.Equal(DomainErrorCode.EntryAlreadyReversed, doubleRevEx.ErrorCode);
        Assert.Equal(DomainErrorCode.CannotReverseReversalEntry, revOfRevEx.ErrorCode);
    }

    [Fact]
    public void FrozenAccount_RejectsExpenseEvenIfZeroCentShareAndRejectsSettlement()
    {
        var (group, alice, bob, charlie) = GroupTestFixtures.CreateThreeMemberGroup();
        group.FreezeMember(charlie.AccountId);

        var expEx = Assert.Throws<DomainException>(() =>
            LedgerDomainService.PostEqualExpense(
                group,
                "Tiny",
                0.01m,
                alice.AccountId,
                [alice.AccountId, bob.AccountId, charlie.AccountId],
                "idem-frozen-1"));

        var settleEx = Assert.Throws<DomainException>(() =>
            LedgerDomainService.PostSettlement(
                group,
                charlie.AccountId,
                alice.AccountId,
                10.00m,
                "idem-frozen-2"));

        Assert.Equal(DomainErrorCode.AccountFrozen, expEx.ErrorCode);
        Assert.Equal(DomainErrorCode.AccountFrozen, settleEx.ErrorCode);
    }

    [Fact]
    public void SelfSettlement_WrongGroupMember_AndArchivedGroup_AreRejected()
    {
        var (group, alice, bob, _) = GroupTestFixtures.CreateThreeMemberGroup();
        var (otherGroup, otherAlice, _, _) = GroupTestFixtures.CreateThreeMemberGroup();

        var selfEx = Assert.Throws<DomainException>(() =>
            LedgerDomainService.PostSettlement(group, alice.AccountId, alice.AccountId, 10.00m, "idem-self"));

        var crossEx = Assert.Throws<DomainException>(() =>
            LedgerDomainService.PostSettlement(group, alice.AccountId, otherAlice.AccountId, 10.00m, "idem-cross"));

        group.Archive();
        var archivedEx = Assert.Throws<DomainException>(() =>
            LedgerDomainService.PostSettlement(group, bob.AccountId, alice.AccountId, 10.00m, "idem-arch"));

        Assert.Equal(DomainErrorCode.SelfSettlementNotAllowed, selfEx.ErrorCode);
        Assert.Equal(DomainErrorCode.MemberNotFound, crossEx.ErrorCode);
        Assert.Equal(DomainErrorCode.GroupArchived, archivedEx.ErrorCode);
    }
}