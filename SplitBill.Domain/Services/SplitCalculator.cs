using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;
using SplitBill.Domain.ValueObjects;

namespace SplitBill.Domain.Services;

public static class SplitCalculator
{
    public static IReadOnlyList<ExpenseSplitAllocation> CalculateEqualAllocations(
        decimal totalAmount,
        CurrencyCode currency,
        IReadOnlyCollection<Guid> participantAccountIds)
    {
        ArgumentNullException.ThrowIfNull(participantAccountIds);

        if (participantAccountIds.Count == 0)
        {
            throw new DomainException(
                DomainErrorCode.EmptyParticipants,
                "At least one split participant is required.");
        }

        var seen = new HashSet<Guid>();
        foreach (var accountId in participantAccountIds)
        {
            if (accountId == Guid.Empty)
            {
                throw new DomainException(
                    DomainErrorCode.MemberNotFound,
                    "Participant AccountId cannot be empty.");
            }

            if (!seen.Add(accountId))
            {
                throw new DomainException(
                    DomainErrorCode.DuplicateParticipant,
                    $"Participant '{accountId}' appears more than once in the split.",
                    new Dictionary<string, object?> { ["accountId"] = accountId });
            }
        }

        var validatedTotal = Money.Create(totalAmount, currency, allowZero: false, allowNegative: false);
        var totalMinor = validatedTotal.ToMinorUnits();

        // LEARN: CRITICAL DETERMINISM RULE!
        // Sort participants by AccountId ascending so MAUI preview and Backend commit
        // ALWAYS award the extra +0.01 remainder cents to the exact same members,
        // regardless of JSON array order or database row order.
        var orderedIds = participantAccountIds.OrderBy(id => id).ToArray();
        var count = orderedIds.Length;
        var baseMinor = totalMinor / count;
        var remainder = totalMinor % count;

        var allocations = new List<ExpenseSplitAllocation>(count);
        for (var i = 0; i < count; i++)
        {
            var shareMinor = baseMinor + (i < remainder ? 1L : 0L);

            // LEARN: When splitting 0.01 across 3 people, shares are 0.01, 0.00, 0.00.
            // Skip 0.00 shares so zero-amount LedgerLines are never persisted.
            if (shareMinor == 0L)
            {
                continue;
            }

            var shareAmount = Money.FromMinorUnits(shareMinor, currency).Amount;
            allocations.Add(new ExpenseSplitAllocation(orderedIds[i], shareAmount));
        }

        return allocations;
    }

    public static IReadOnlyList<ExpenseSplitAllocation> ValidateExactAllocations(
        decimal totalAmount,
        CurrencyCode currency,
        IReadOnlyCollection<ExpenseSplitAllocation> allocations)
    {
        ArgumentNullException.ThrowIfNull(allocations);

        if (allocations.Count == 0)
        {
            throw new DomainException(
                DomainErrorCode.EmptyParticipants,
                "At least one split allocation is required.");
        }

        var validatedTotal = Money.Create(totalAmount, currency, allowZero: false, allowNegative: false);

        var seen = new HashSet<Guid>();
        var sum = 0m;

        foreach (var allocation in allocations)
        {
            ArgumentNullException.ThrowIfNull(allocation);

            if (!seen.Add(allocation.AccountId))
            {
                throw new DomainException(
                    DomainErrorCode.DuplicateParticipant,
                    $"Participant '{allocation.AccountId}' appears more than once in allocations.",
                    new Dictionary<string, object?> { ["accountId"] = allocation.AccountId });
            }

            sum += allocation.Amount;
        }

        if (sum != validatedTotal.Amount)
        {
            throw new DomainException(
                DomainErrorCode.SplitSumMismatch,
                $"Exact split allocations sum to '{sum:F2}' but expense total is '{validatedTotal.Amount:F2}'.",
                new Dictionary<string, object?>
                {
                    ["allocationsSum"] = sum,
                    ["totalAmount"] = validatedTotal.Amount
                });
        }

        return allocations.ToList();
    }
}