using SplitBill.Domain.Entities;
using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;
using SplitBill.Domain.ValueObjects;

namespace SplitBill.Domain.Services;

// LEARN: ExpenseGroup and JournalEntry are separate Aggregate Roots (so you don't have to load
// thousands of historical JournalEntries just to post one expense). A stateless Domain Service
// coordinates invariants across both aggregates cleanly.
public static class LedgerDomainService
{
    public static JournalEntry PostEqualExpense(
        ExpenseGroup group,
        string title,
        decimal totalAmount,
        Guid paidByAccountId,
        IReadOnlyCollection<Guid> participantAccountIds,
        string idempotencyKey,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(participantAccountIds);

        group.EnsureActive();

        // LEARN: Validate ALL participating accounts BEFORE calculating allocations!
        // Even if a Frozen member's share in a 0.01/3-way split would round to 0.00,
        // they still participated in the request and must be rejected up front.
        EnsureMemberActive(group, paidByAccountId);
        foreach (var participantId in participantAccountIds)
        {
            EnsureMemberActive(group, participantId);
        }

        var allocations = SplitCalculator.CalculateEqualAllocations(totalAmount, group.Currency, participantAccountIds);

        return CreateAndApplyExpenseEntry(group, title, totalAmount, paidByAccountId, allocations, idempotencyKey, timeProvider);
    }

    public static JournalEntry PostExactExpense(
        ExpenseGroup group,
        string title,
        decimal totalAmount,
        Guid paidByAccountId,
        IReadOnlyCollection<ExpenseSplitAllocation> allocations,
        string idempotencyKey,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(allocations);

        group.EnsureActive();

        EnsureMemberActive(group, paidByAccountId);
        foreach (var allocation in allocations)
        {
            ArgumentNullException.ThrowIfNull(allocation);
            EnsureMemberActive(group, allocation.AccountId);
        }

        var validatedAllocations = SplitCalculator.ValidateExactAllocations(totalAmount, group.Currency, allocations);

        return CreateAndApplyExpenseEntry(group, title, totalAmount, paidByAccountId, validatedAllocations, idempotencyKey, timeProvider);
    }

    public static JournalEntry PostSettlement(
        ExpenseGroup group,
        Guid fromAccountId,
        Guid toAccountId,
        decimal amount,
        string idempotencyKey,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.EnsureActive();

        if (fromAccountId == toAccountId)
        {
            throw new DomainException(
                DomainErrorCode.SelfSettlementNotAllowed,
                "Cannot record a settlement from an account to itself.");
        }

        var payer = EnsureMemberActive(group, fromAccountId);
        var payee = EnsureMemberActive(group, toAccountId);
        var validatedAmount = Money.Create(amount, group.Currency, allowZero: false, allowNegative: false);

        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();

        // LEARN: Reconciled directly with your MAUI RecordSettlementViewModel preview:
        // Payer (FromAccountId) receives Credit (+Amount) -> moves negative debt toward 0.00.
        // Payee (ToAccountId)   receives Debit  (-Amount) -> reduces positive receivable toward 0.00.
        var entry = JournalEntry.CreatePosted(
            group.GroupId,
            JournalEntryType.Settlement,
            $"Settlement: {payer.DisplayName} -> {payee.DisplayName}",
            idempotencyKey,
            reversedEntryId: null,
            utcNow,
            entryId =>
            [
                LedgerLine.Create(entryId, payer.AccountId, LedgerDirection.Credit, validatedAmount.Amount, group.Currency),
                LedgerLine.Create(entryId, payee.AccountId, LedgerDirection.Debit, validatedAmount.Amount, group.Currency)
            ]);

        ApplyLinesToMembers(group, entry);
        return entry;
    }

    public static JournalEntry ReverseEntry(
        ExpenseGroup group,
        JournalEntry originalEntry,
        string idempotencyKey,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(originalEntry);

        group.EnsureActive();

        if (originalEntry.GroupId != group.GroupId)
        {
            throw new DomainException(
                DomainErrorCode.EntryGroupMismatch,
                $"Journal entry '{originalEntry.JournalEntryId}' does not belong to group '{group.GroupId}'.");
        }

        // LEARN: Policy choice — Frozen accounts have locked balances and cannot be mutated by new entries OR reversals
        // until unfrozen. If your product later decides reversals should bypass Frozen, remove this check intentionally.
        foreach (var line in originalEntry.Lines)
        {
            EnsureMemberActive(group, line.AccountId);
        }

        // Validates Posted status & blocks reversing a Reversal entry.
        originalEntry.MarkReversed();

        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();

        var reversalEntry = JournalEntry.CreatePosted(
            group.GroupId,
            JournalEntryType.Reversal,
            $"Reversal: {originalEntry.Title}",
            idempotencyKey,
            reversedEntryId: originalEntry.JournalEntryId,
            utcNow,
            entryId => originalEntry.Lines
                .Select(line => LedgerLine.Create(
                    entryId,
                    line.AccountId,
                    line.Direction == LedgerDirection.Credit ? LedgerDirection.Debit : LedgerDirection.Credit,
                    line.Amount,
                    group.Currency))
                .ToList());

        ApplyLinesToMembers(group, reversalEntry);
        return reversalEntry;
    }

    private static JournalEntry CreateAndApplyExpenseEntry(
        ExpenseGroup group,
        string title,
        decimal totalAmount,
        Guid paidByAccountId,
        IReadOnlyList<ExpenseSplitAllocation> allocations,
        string idempotencyKey,
        TimeProvider? timeProvider)
    {
        var validatedTotal = Money.Create(totalAmount, group.Currency, allowZero: false, allowNegative: false);
        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();

        // LEARN: Keeping the Payer line (CR +TotalAmount) separate from Participant lines (DR -Share)
        // works identically whether the payer IS included in the split or pays strictly on behalf of others.
        var entry = JournalEntry.CreatePosted(
            group.GroupId,
            JournalEntryType.ExpenseSplit,
            title,
            idempotencyKey,
            reversedEntryId: null,
            utcNow,
            entryId =>
            {
                var lines = new List<LedgerLine>(1 + allocations.Count)
                {
                    LedgerLine.Create(entryId, paidByAccountId, LedgerDirection.Credit, validatedTotal.Amount, group.Currency)
                };

                foreach (var allocation in allocations)
                {
                    lines.Add(LedgerLine.Create(
                        entryId,
                        allocation.AccountId,
                        LedgerDirection.Debit,
                        allocation.Amount,
                        group.Currency));
                }

                return lines;
            });

        ApplyLinesToMembers(group, entry);
        return entry;
    }

    private static MemberAccount EnsureMemberActive(ExpenseGroup group, Guid accountId)
    {
        var member = group.GetMemberOrThrow(accountId);
        if (member.Status == AccountStatus.Frozen)
        {
            throw new DomainException(
                DomainErrorCode.AccountFrozen,
                $"Account '{member.DisplayName}' ({accountId}) is frozen.",
                new Dictionary<string, object?> { ["accountId"] = accountId });
        }

        return member;
    }

    private static void ApplyLinesToMembers(ExpenseGroup group, JournalEntry entry)
    {
        foreach (var line in entry.Lines)
        {
            var member = group.GetMemberOrThrow(line.AccountId);
            member.ApplyLedgerDelta(line.SignedAmount);
        }

        group.EnsureGroupBalancedInvariant();
    }
}