using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.ValueObjects;

public sealed record ExpenseSplitAllocation
{
    public Guid AccountId { get; }
    public decimal Amount { get; }

    public ExpenseSplitAllocation(Guid accountId, decimal amount)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(
                DomainErrorCode.MemberNotFound,
                "Allocation AccountId cannot be empty.");
        }

        // LEARN: Reusing Money.Create ensures every allocation is strictly > 0 and <= 2 decimal places.
        // Negative allocations would secretly credit a participant instead of debiting their share.
        var validated = Money.Create(amount, CurrencyCode.USD, allowZero: false, allowNegative: false);

        AccountId = accountId;
        Amount = validated.Amount;
    }
}