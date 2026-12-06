using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;
using SplitBill.Domain.ValueObjects;

namespace SplitBill.Domain.Entities;

public sealed class LedgerLine
{
    public Guid LedgerLineId { get; private set; }
    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public LedgerDirection Direction { get; private set; }

    // LEARN: Always store Amount as strictly positive (> 0) paired with Direction (Credit/Debit).
    // Mixing signed amounts with Debit/Credit flags is a classic source of double-negative bugs.
    public decimal Amount { get; private set; }

    public decimal SignedAmount => Direction == LedgerDirection.Credit ? Amount : -Amount;

    private LedgerLine(
        Guid ledgerLineId,
        Guid journalEntryId,
        Guid accountId,
        LedgerDirection direction,
        decimal amount)
    {
        LedgerLineId = ledgerLineId;
        JournalEntryId = journalEntryId;
        AccountId = accountId;
        Direction = direction;
        Amount = amount;
    }

    internal static LedgerLine Create(
        Guid journalEntryId,
        Guid accountId,
        LedgerDirection direction,
        decimal amount,
        CurrencyCode currency)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException(
                DomainErrorCode.MemberNotFound,
                "LedgerLine AccountId cannot be empty.");
        }

        // Enforces strictly > 0 (zero-value ledger lines are forbidden) and <= 2 decimal places.
        var validated = Money.Create(amount, currency, allowZero: false, allowNegative: false);

        return new LedgerLine(
            Guid.NewGuid(),
            journalEntryId,
            accountId,
            direction,
            validated.Amount);
    }

    private LedgerLine() { }
}