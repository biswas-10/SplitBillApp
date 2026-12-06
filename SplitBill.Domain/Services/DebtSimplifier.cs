using SplitBill.Domain.Entities;
using SplitBill.Domain.Exceptions;
using SplitBill.Domain.ValueObjects;

namespace SplitBill.Domain.Services;

public static class DebtSimplifier
{
    public static IReadOnlyList<SuggestedSettlement> Simplify(IReadOnlyCollection<MemberAccount> members)
    {
        ArgumentNullException.ThrowIfNull(members);

        if (members.Count == 0)
        {
            return [];
        }

        var netSum = members.Sum(m => m.NetBalance);
        if (netSum != 0m)
        {
            throw new DomainException(
                DomainErrorCode.GroupBalanceInvariantViolated,
                $"Cannot simplify debts when group net balance sum is '{netSum}' instead of 0.00.");
        }

        // LEARN: Greedy Min-Cash-Flow matching:
        // Sort largest creditors and largest debtors descending, with AccountId ascending as a
        // deterministic tie-breaker so UI suggestions never flicker between refreshes.
        var creditors = members
            .Where(m => m.NetBalance > 0m)
            .OrderByDescending(m => m.NetBalance)
            .ThenBy(m => m.AccountId)
            .Select(m => (m.AccountId, Remaining: m.NetBalance))
            .ToArray();

        var debtors = members
            .Where(m => m.NetBalance < 0m)
            .OrderByDescending(m => Math.Abs(m.NetBalance))
            .ThenBy(m => m.AccountId)
            .Select(m => (m.AccountId, Remaining: Math.Abs(m.NetBalance)))
            .ToArray();

        var suggestions = new List<SuggestedSettlement>();
        var c = 0;
        var d = 0;

        while (c < creditors.Length && d < debtors.Length)
        {
            var transfer = Math.Min(creditors[c].Remaining, debtors[d].Remaining);
            suggestions.Add(new SuggestedSettlement(
                fromAccountId: debtors[d].AccountId,
                toAccountId: creditors[c].AccountId,
                amount: transfer));

            creditors[c].Remaining -= transfer;
            debtors[d].Remaining -= transfer;

            if (creditors[c].Remaining == 0m) c++;
            if (debtors[d].Remaining == 0m) d++;
        }

        return suggestions;
    }
}