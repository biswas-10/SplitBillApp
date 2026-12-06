using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.ValueObjects;

// LEARN: Maps 1:1 to your MAUI SuggestedSettlementDto ("Settle Full Owed Amount" quick-fill chip).
public sealed record SuggestedSettlement
{
    public Guid FromAccountId { get; }
    public Guid ToAccountId { get; }
    public decimal Amount { get; }

    public SuggestedSettlement(Guid fromAccountId, Guid toAccountId, decimal amount)
    {
        if (fromAccountId == Guid.Empty || toAccountId == Guid.Empty)
        {
            throw new DomainException(
                DomainErrorCode.MemberNotFound,
                "Settlement account IDs cannot be empty.");
        }

        if (fromAccountId == toAccountId)
        {
            throw new DomainException(
                DomainErrorCode.SelfSettlementNotAllowed,
                "Payer and payee cannot be the same account.");
        }

        var validated = Money.Create(amount, CurrencyCode.USD, allowZero: false, allowNegative: false);

        FromAccountId = fromAccountId;
        ToAccountId = toAccountId;
        Amount = validated.Amount;
    }
}