using SplitBill.Domain.Entities;
using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;
using SplitBill.Domain.ValueObjects;

namespace SplitBill.Domain.Services;

public static class LedgerDomainService
{
    public static JournalEntry PostEqualExpense(
        ExpenseGroup group,
        string title,
        decimal totalAmount,
        Guid paidByAccountId,
        IReadOnlyCollection<Guid> participantAccountIds,
        string idempotencyKey,
        Guid createdByUserId,
        string createdByUsername,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(participantAccountIds);

        group.EnsureActive();
        EnsureActorEligible(group, createdByUserId);

        EnsureMemberEligible(group, paidByAccountId);
        foreach (var participantId in participantAccountIds)
        {
            EnsureMemberEligible(group, participantId);
        }

        var allocations = SplitCalculator.CalculateEqualAllocations(totalAmount, group.Currency, participantAccountIds);

        return CreateAndApplyExpenseEntry(
            group,
            title,
            totalAmount,
            paidByAccountId,
            allocations,
            idempotencyKey,
            createdByUserId,
            createdByUsername,
            timeProvider);
    }

    public static JournalEntry PostExactExpense(
        ExpenseGroup group,
        string title,
        decimal totalAmount,
        Guid paidByAccountId,
        IReadOnlyCollection<ExpenseSplitAllocation> allocations,
        string idempotencyKey,
        Guid createdByUserId,
        string createdByUsername,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(allocations);

        group.EnsureActive();
        EnsureActorEligible(group, createdByUserId);

        EnsureMemberEligible(group, paidByAccountId);
        foreach (var allocation in allocations)
        {
            ArgumentNullException.ThrowIfNull(allocation);
            EnsureMemberEligible(group, allocation.AccountId);
        }

        var validatedAllocations = SplitCalculator.ValidateExactAllocations(totalAmount, group.Currency, allocations);

        return CreateAndApplyExpenseEntry(
            group,
            title,
            totalAmount,
            paidByAccountId,
            validatedAllocations,
            idempotencyKey,
            createdByUserId,
            createdByUsername,
            timeProvider);
    }

    public static JournalEntry RecordSettlement(
        ExpenseGroup group,
        Guid fromAccountId,
        Guid toAccountId,
        decimal amount,
        string idempotencyKey,
        Guid createdByUserId,
        string createdByUsername,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(group);

        group.EnsureActive();
        EnsureActorEligible(group, createdByUserId);

        if (fromAccountId == toAccountId)
        {
            throw new DomainException(
                DomainErrorCode.SelfSettlementNotAllowed,
                "Cannot record a settlement from an account to itself.");
        }

        var payer = EnsureMemberEligible(group, fromAccountId);
        var payee = EnsureMemberEligible(group, toAccountId);
        var validatedAmount = Money.Create(amount, group.Currency, allowZero: false, allowNegative: false);

        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();

        var entry = JournalEntry.CreatePosted(
            group.GroupId,
            JournalEntryType.Settlement,
            $"Settlement: {payer.DisplayName} -> {payee.DisplayName}",
            idempotencyKey,
            reversedEntryId: null,
            createdByUserId,
            createdByUsername,
            reversedByUserId: null,
            reversedByUsername: null,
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
        Guid reversedByUserId,
        string reversedByUsername,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(originalEntry);

        group.EnsureActive();
        EnsureActorEligible(group, reversedByUserId);

        if (originalEntry.GroupId != group.GroupId)
        {
            throw new DomainException(
                DomainErrorCode.EntryGroupMismatch,
                $"Journal entry '{originalEntry.JournalEntryId}' does not belong to group '{group.GroupId}'.");
        }

        foreach (var line in originalEntry.Lines)
        {
            EnsureMemberEligible(group, line.AccountId);
        }

        originalEntry.MarkReversed(reversedByUserId, reversedByUsername);

        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();

        var reversalEntry = JournalEntry.CreatePosted(
            group.GroupId,
            JournalEntryType.Reversal,
            $"Reversal: {originalEntry.Title}",
            idempotencyKey,
            reversedEntryId: originalEntry.JournalEntryId,
            createdByUserId: reversedByUserId,
            createdByUsername: reversedByUsername,
            reversedByUserId: reversedByUserId,
            reversedByUsername: reversedByUsername,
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
        Guid createdByUserId,
        string createdByUsername,
        TimeProvider? timeProvider)
    {
        var validatedTotal = Money.Create(totalAmount, group.Currency, allowZero: false, allowNegative: false);
        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();

        var entry = JournalEntry.CreatePosted(
            group.GroupId,
            JournalEntryType.ExpenseSplit,
            title,
            idempotencyKey,
            reversedEntryId: null,
            createdByUserId,
            createdByUsername,
            reversedByUserId: null,
            reversedByUsername: null,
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

    private static void EnsureActorEligible(ExpenseGroup group, Guid actorUserId)
    {
        var actor = group.GetMemberByUserIdOrThrow(actorUserId);
        actor.EnsureCanParticipateInLedger();
    }

    private static MemberAccount EnsureMemberEligible(ExpenseGroup group, Guid accountId)
    {
        var member = group.GetMemberOrThrow(accountId);
        member.EnsureCanParticipateInLedger();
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
